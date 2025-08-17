from flask import Flask, request, jsonify
import torch
from transformers import BertTokenizerFast, BertForTokenClassification
from rapidfuzz import process
from cltk import NLP
from cltk.morphology.lat import CollatinusDecliner
import os

#Loads in model, analyses player input and generates error tags
print("Current working directory:", os.getcwd())

app = Flask(__name__)

#Initialising CLTK Latin NLP 
nlp = NLP(language="lat", suppress_banner=True)
decliner = CollatinusDecliner()

abbr = {"m" : "masculine", "f" : "feminine", "n" : "neuter", 
        "p" : "plural", "s" : "singular",
        "1" : "first", "2" : "second", "3" : "third"}
caseAbbr = {"a" : "accusative", "n" : "nominative",}

#Loads model and tokenizer on startup
model_dir = r"M:\Unity\Sacred Grove\Assets\Scripts\latin_tagger_model"
tokenizer = BertTokenizerFast.from_pretrained(model_dir)
model = BertForTokenClassification.from_pretrained(model_dir)
model.eval()

id2label = model.config.id2label

def parse_code(code):
    if code.startswith('v'):
        return parse_verb_code(code)
    else:
        return parse_noun_code(code)

#If verb, parses the string of letters (abbreviations) into understandable words
def parse_verb_code(code):
    persons = {'1': 'first', '2': 'second', '3': 'third'}
    tenses = {
        'p': 'present', 'i': 'imperfect',
        'f': 'future', 'r': 'perfect',
        'l': 'pluperfect', 't': 'future perfect'
    }
    numbers = {'s': 'singular', 'p': 'plural'}

    person = persons.get(code[1], '')
    number = numbers.get(code[2], '')
    tense = tenses.get(code[3:4], '')

    return {
        'part_of_speech': 'verb',
        'person': person,
        'number': number,
        'tense': tense
    }

#If noun, parses the string of letters (abbreviations) into understandable words
def parse_noun_code(code):
    numbers = {'s': 'singular', 'p': 'plural'}
    cases = {'n': 'nominative', 'a': 'accusative', 'g': 'genitive', 'd': 'dative', 'b': 'ablative'}
    genders = {'m': 'masculine', 'f': 'feminine', 'n': 'neuter'}

    number = numbers.get(code[2], '')
    gender = genders.get(code[6],'')
    case = cases.get(code[7], '')

    return {
        'part_of_speech': 'noun',
        'number': number,
        'case': case,
        'gender': gender
    }


#Uses RapizFuzz to check for misspellings
def check_spelling(words, latin_list, threshold = 85):
    
    filtered_words = [word for word in latin_list if len(word) > 1]
    corrected = []
    for word in words:
        match, score, _ = process.extractOne(word.lower(), filtered_words)
        if score == 100:
            corrected.append(match)
            print(f"Perfect match for '{word}', keeping original.")
        elif score >= threshold and abs(len(match) - len(word)) <= 2:
            print(f"Correcting '{word}' to '{match}' (score: {score})")
            corrected.append(match)
        else:
            print(f"No good match for '{word}', keeping original.")
            corrected.append(word)
    return corrected   

def load_latin_list(filename):
    script_dir = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(script_dir, filename)
    with open(path, 'r', encoding='utf-8') as f:
        return [line.strip().lower() for line in f if line.strip()]

def predict_tags(tokens):
    encoding = tokenizer(tokens,
                         is_split_into_words=True,
                         return_tensors="pt",
                         truncation=True,
                         padding=True,
                         max_length=128)

    with torch.no_grad():
        outputs = model(**encoding)
    logits = outputs.logits
    predictions = torch.argmax(logits, dim=-1).squeeze().tolist()

    word_ids = encoding.word_ids(batch_index=0)

    pred_labels = []
    current_word = None
    for idx, word_idx in enumerate(word_ids):
        if word_idx is None:
            continue
        if word_idx != current_word:
            label_id = predictions[idx]
            label = id2label[label_id]
            pred_labels.append(label)
            current_word = word_idx

    return list(zip(tokens, pred_labels))

def fix_error(token,tag):
    cltkDoc = nlp.analyze(token)

    try:
        lemma = cltkDoc.lemmata[0]
        pos = cltkDoc.pos[0]
        features = cltkDoc.morphosyntactic_features[0]
    except IndexError:
        print(f"Could not analyse {token}")
    
    print(f"Token: {token}, Lemma: {lemma}, POS: {pos}, Features: {features}")
    
    #Split at _
    tag_parts = tag.lower().split("_")
    if len(tag_parts) < 3:
        print(f"Invalid tag format: {tag}")
        return token
    
    category, feature, target_value = tag_parts
    if '-' in target_value:
        from_val, to_val = target_value.split('-')
    else:
        print(f"Invalid feature conversion in tag: {tag}")
        return token
    
    forms = []
    #Finds correct form based on model generated error tag
    if category == "adj":
        if feature == "number":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "noun" and repr(features["Case"][0]) == info.get("case") and repr(features["Gender"][0]) == info.get("gender") and info.get("number") == abbr[to_val] :
                    forms.append(form)
        elif feature == "gender":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "noun" and repr(features["Case"][0]) == info.get("case") and repr(features["Number"][0]) == info.get("number") and info.get("gender") == abbr[to_val] :
                    if form != token:
                        forms.append(form)
        elif feature == "case":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "noun" and repr(features["Gender"][0]) == info.get("gender") and repr(features["Number"][0]) == info.get("number") and info.get("case") == caseAbbr[to_val] :
                    if form != token:
                        forms.append(form)
    elif category == "noun":
        if feature == "number":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "noun" and repr(features["Case"][0]) == info.get("case") and info.get("number") == abbr[to_val] :
                    forms.append(form)
        elif feature == "case":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "noun" and repr(features["Number"][0]) == info.get("number") and info.get("case") == caseAbbr[to_val] :
                    if form != token:
                        forms.append(form)
    elif category == "verb":
        if feature == "number":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "verb" and repr(features["Person"][0]) == info.get("person") and repr(features["Tense"][0]) == info.get("tense") and info.get("number") == abbr[to_val] :
                    forms.append(form)
        elif feature == "person":
            results = decliner.decline(lemma)
            for result in results:
                form, code = result
                info = parse_code(code)
                if info.get("part_of_speech") == "verb" and repr(features["Number"][0]) == info.get("number") and repr(features["Tense"][0]) == info.get("tense") and info.get("person") == abbr[to_val] :
                    forms.append(form)
    return forms[0]



#Establishes flask app - Grabs sent latin sentence from Unity, predicts, sends results
@app.route('/predict', methods=['POST'])
def predict():
    latin_list = load_latin_list("Latin_Words_Plus_Dataset.txt")
    data = request.json
    text = data.get("text", "")
    tokens = text.split()
    correctWords = check_spelling(tokens, latin_list)
    tagged = predict_tags(correctWords)
    #Converts for json 
    ts = []
    tags = []
    correct  = []
    for token,tag in tagged:
        ts.append(token)
        tags.append(tag)
        if tag != "KEEP":
            correct.append(fix_error(token,tag))
        else:
            correct.append(token)
    zipped = list(zip(ts, tags,correct))
    result = [{"token": t, "tag": tag, "correct": correct} for t, tag, correct in zipped]
    return jsonify(result)

if __name__ == '__main__':
    app.run(host='0.0.0.0', port=5000)
