import pandas as pd
import numpy as np
from transformers import BertTokenizerFast, BertForTokenClassification, Trainer, TrainingArguments,EarlyStoppingCallback
from datasets import Dataset
from sklearn.metrics import classification_report, accuracy_score, f1_score, precision_score, recall_score
import random
import torch
from collections import defaultdict
import torch.nn as nn
import torch.serialization

#Unused in the code, however was used to solve pickle-related errors when continuing training on an existing model
import numpy.core.multiarray 

from sklearn.utils.class_weight import compute_class_weight
from collections import defaultdict

#Trains BERT model on generated dataset, shows evaluation metrics

#Used to solve errors when continuing training on an existing model
torch.serialization.add_safe_globals([
    np.core.multiarray._reconstruct,
    np.ndarray,
    np.dtype,
    np.uint32,
    np.generic,
    np.dtypes.UInt32DType,
])

#Sets seeds for reproducability
SEED = 37
random.seed(SEED)
np.random.seed(SEED)
torch.manual_seed(SEED)
torch.cuda.manual_seed_all(SEED)

#The $ symbol was throwing errors, replaces with empty
def clean_tags(val):
    if isinstance(val, str):
        return [t.replace("$", "") for t in val.split()]
    elif isinstance(val, list):
        return [t.replace("$", "") for t in val]
    else:
        raise ValueError(f"Unexpected tag format: {val}")

print("Loading dataset...")
df = pd.read_csv("latin_tagged_dataset.csv")

#Cleans and shuffles data
df = df.sample(frac=1, random_state=SEED).reset_index(drop=True)
df["tokens"] = df["incorrect"].apply(lambda x: x.split())
df["tags"] = df["tags"].apply(clean_tags)

#Ensures each tag (except $KEEP) has 100 samples for evaluation
tag_to_indices = defaultdict(list)

for idx, row in df.iterrows():
    for tag in row["tags"]:
        if tag != "KEEP":
            tag_to_indices[tag].append(idx)

eval_indices = set()
train_indices = set()

for tag, indices in tag_to_indices.items():
    if len(indices) < 100:
        raise ValueError(f"Tag {tag} has less than 100 rows")
    selected_eval = random.sample(indices, 100)
    selected_train = [idx for idx in indices if idx not in selected_eval]
    eval_indices.update(selected_eval)
    train_indices.update(selected_train)

eval_df = df.loc[list(eval_indices)].sample(frac=1, random_state=SEED).reset_index(drop=True)
train_df = df.loc[list(train_indices)].sample(frac=1, random_state=SEED).reset_index(drop=True)

print(f"Balanced eval set: {len(eval_df)} rows")
print(f"Balanced train set: {len(train_df)} rows")

#Maps labels to integers 
all_labels = sorted({label for taglist in df["tags"] for label in taglist})
label2id = {label: i for i, label in enumerate(all_labels)}
id2label = {i: label for label, i in label2id.items()}
print(f"{len(label2id)} labels identified: {list(label2id.keys())}")

# Flattens all tags from the training set
flat_train_labels = [label for tags in train_df["tags"] for label in tags]
train_label_ids = [label2id[label] for label in flat_train_labels]

#Calculates balanced class weights
weights_array = compute_class_weight(
    class_weight="balanced",
    classes=np.arange(len(label2id)),
    y=train_label_ids
)

#Lowers weight of KEEP due to overrepresentation
weights_array[label2id['KEEP']] *= 0.25

class_weights_tensor = torch.tensor(weights_array, dtype=torch.float)

train_dataset = Dataset.from_pandas(train_df[["tokens", "tags"]].copy(deep=True))
eval_dataset = Dataset.from_pandas(eval_df[["tokens", "tags"]].copy(deep=True))

#Loads multilingual tokenizer
tokenizer = BertTokenizerFast.from_pretrained("bert-base-multilingual-cased")

#Bert works with subword tokens, not words
#Breaks words into smaller sections, assigns tags to first subword
#Assigns -100 to other subwords
def tokenize_and_align(example):
    tokenized = tokenizer(
        example["tokens"],
        truncation=True,
        padding="max_length",
        is_split_into_words=True,
        max_length=128
    )
    word_ids = tokenized.word_ids()
    aligned_labels = []
    previous_word_idx = None

    for word_idx in word_ids:
        if word_idx is None:
            aligned_labels.append(-100)
        elif word_idx != previous_word_idx:
            aligned_labels.append(label2id[example["tags"][word_idx]])
        else:
            aligned_labels.append(-100)
        previous_word_idx = word_idx

    tokenized["labels"] = aligned_labels
    return tokenized

print("Tokenizing...")
tokenized_train = train_dataset.map(tokenize_and_align, batched=False)
tokenized_eval = eval_dataset.map(tokenize_and_align, batched=False)

#Overrides the Trainer in order to apply class-weighted loss
class WeightedLossTrainer(Trainer):
    def compute_loss(self, model, inputs, return_outputs=False):
        labels = inputs.get("labels")
        outputs = model(**inputs)
        logits = outputs.get("logits")
        loss_fct = nn.CrossEntropyLoss(weight=class_weights_tensor, ignore_index=-100)
        loss = loss_fct(logits.view(-1, model.config.num_labels), labels.view(-1))
        return (loss, outputs) if return_outputs else loss


#Calculates evaluation metrics
def compute_metrics(p):
    predictions, labels = p
    predictions = np.argmax(predictions, axis=2)

    correct_counts = defaultdict(int)
    total_counts = defaultdict(int)

    true_labels = []
    true_preds = []

    for pred, label in zip(predictions, labels):
        curr_preds = []
        curr_labels = []
        for p_i, l_i in zip(pred, label):
            if l_i != -100:
                true_label = id2label[l_i]
                pred_label = id2label[p_i]
                curr_labels.append(true_label)
                curr_preds.append(pred_label)

                total_counts[true_label] += 1
                if p_i == l_i:
                    correct_counts[true_label] += 1
        true_preds.append(curr_preds)
        true_labels.append(curr_labels)

    #Flattens
    flat_true = [l for sub in true_labels for l in sub]
    flat_pred = [p for sub in true_preds for p in sub]

    print("Sample prediction:", true_preds[0])
    print("Sample true:     ", true_labels[0])
    print("Classification Report:\n", classification_report(flat_true, flat_pred, digits=4, zero_division=0))

    precision = precision_score(flat_true, flat_pred, average='macro', zero_division=0)
    recall = recall_score(flat_true, flat_pred, average='macro', zero_division=0)
    f1 = f1_score(flat_true, flat_pred, average='macro', zero_division=0)
    accuracy = accuracy_score(flat_true, flat_pred)
    #F0.5 calculation with an added + 1e-8 for zero division errors
    f05 = (1 + 0.5**2) * (precision * recall) / ((0.5**2 * precision) + recall + 1e-8)

    print("\nCorrect tag counts (per tag):")
    for tag in sorted(total_counts.keys()):
        correct = correct_counts[tag]
        total = total_counts[tag]
        print(f"  {tag}: {correct} / {total} ({correct/total:.2%} accuracy)")

    metrics = {
        "accuracy": accuracy,
        "f1": f1,
        "f0.5": f05,
    }

    metrics.update({
        f"correct_{tag}": correct_counts[tag] for tag in total_counts.keys()
    })
    metrics.update({
        f"total_{tag}": total_counts[tag] for tag in total_counts.keys()
    })

    return metrics

#Loads BERT model pretrained on multilingual cased (no official Latin specific)
model = BertForTokenClassification.from_pretrained(
    "bert-base-multilingual-cased",
    num_labels=len(label2id),
    id2label=id2label,
    label2id=label2id
)
#Trains for 10 epochs, evaluates and saves every epoch, keeps best model based on f1 score
training_args = TrainingArguments(
    output_dir="./latin_tagger_model",
    per_device_train_batch_size=16,
    per_device_eval_batch_size=16,
    num_train_epochs=10,
    logging_dir="./logs",
    evaluation_strategy="epoch",
    save_strategy="epoch",
    logging_steps=50,
    save_total_limit=1,
    load_best_model_at_end=True,
    metric_for_best_model="f1",
    greater_is_better=True,
    seed=SEED
)

#Assigns trainer with early stopping, evaluation metrics
trainer = WeightedLossTrainer(
    model=model,
    args=training_args,
    train_dataset=tokenized_train,
    eval_dataset=tokenized_eval,
    tokenizer=tokenizer,
    compute_metrics=compute_metrics,
    callbacks=[EarlyStoppingCallback(early_stopping_patience=2)]
)

print("Training...")
trainer.train()

print("Saving model...")
model.save_pretrained("./latin_tagger_model")
tokenizer.save_pretrained("./latin_tagger_model")