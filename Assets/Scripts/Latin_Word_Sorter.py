from cltk import NLP
import pandas as pd
from collections import defaultdict
import os

#Load saved list of Latin words
#Obtained from https://ota.bodleian.ox.ac.uk/repository/xmlui/handle/20.500.12024/1191
script_dir = os.path.dirname(os.path.abspath(__file__))
path = os.path.join(script_dir, "Latin_Words.txt")
with open(path, 'r', encoding='utf-8') as f:
    words = [line.strip().lower() for line in f if line.strip()]

nlp = NLP(language="lat")
pos_buckets = defaultdict(set)

#Analyse each word with CLTK to ensure features exist in CLTK database
for word in words:
    print(word)
    doc = nlp.analyze(word)
    for pos,lemma in zip(doc.pos, doc.lemmata):
        if pos in ["NOUN", "VERB", "ADJ"]:
            pos_buckets[pos].add(lemma)

print("SORTED")

data = {
    "noun": list(pos_buckets["NOUN"]),
    "verb": list(pos_buckets["VERB"]),
    "adj": list(pos_buckets["ADJ"])
}

#Ensures equal length of data to avoid pandas error
max_len = max(len(col) for col in data.values())
for key in data:
    data[key] += [""] * (max_len - len(data[key]))

#Dataset saved as latin_words_class.csv
#Due to further processing of this csv, a copy was created beforehand entitled "latin_words_class - Step1.csv"
df = pd.DataFrame(data)
df.to_csv("latin_words_class.csv", index=False)
print("Saved latin_words_class.csv")