#Due to missing words in the Latin dictionary, 
#this takes each word from the created dataset and
#adds them to a seprate list. used for spelling correction
import pandas as pd

with open('Latin_Words_Plus_Dataset.txt', 'r', encoding='utf-8') as f:
    latin_words = set(line.strip() for line in f if line.strip())

df = pd.read_csv('latin_tagged_dataset.csv')

#Iterates through each row in dataset
#Grabs words from correct and incorrect to add to dictionary
new_words = set()

for _, row in df.iterrows():
    incorrect_words = row['incorrect'].split()
    correct_words = row['correct'].split()
    
    for word in incorrect_words + correct_words:
        if word not in latin_words:
            new_words.add(word)

#Adds new words to the file
if new_words:
    with open('Latin_Words_Plus_Dataset.txt', 'a', encoding='utf-8') as f:
        for word in sorted(new_words):
            f.write(f'{word}\n')

print(f"{len(new_words)} new words added to Latin_Words_Plus_Dataset.txt.")