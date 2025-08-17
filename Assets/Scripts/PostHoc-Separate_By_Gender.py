import csv
# Created post-hoc for the purpose of understanding results of the model. 
# Adds all adjectives to a corresponding gender-based csv for analysi

input_file = 'latin_tagged_dataset.csv'
masc_file = 'masculine_adjectives.csv'
fem_file = 'feminine_adjectives.csv'
neut_file = 'neuter_adjectives.csv'

masculine = set()
feminine = set()
neuter = set()

#Reads through Latin dataset, grabs all forms of adjectives and separates them into separate sets
with open(input_file, newline='', encoding='utf-8') as csvfile:
    reader = csv.DictReader(csvfile)
    for row in reader:
        tags = row['tags']
        #tags with adj_gender tell us two word forms, incorrect and correct
        if 'ADJ_GENDER_' in tags:
            incorrect_adj = row['incorrect'].split()[0]
            correct_adj = row['correct'].split()[0]

            gender_tag = [tag for tag in tags.split() if tag.startswith('$ADJ_GENDER_')][0]
            from_gender, to_gender = gender_tag.split('_')[-1].split('-')

            if from_gender == 'm':
                masculine.add(incorrect_adj)
            elif from_gender == 'f':
                feminine.add(incorrect_adj)
            elif from_gender == 'n':
                neuter.add(incorrect_adj)

            if to_gender == 'm':
                masculine.add(correct_adj)
            elif to_gender == 'f':
                feminine.add(correct_adj)
            elif to_gender == 'n':
                neuter.add(correct_adj)

#Saves to files
def save_csv(words, filename):
    with open(filename, 'w', newline='', encoding='utf-8') as f:
        writer = csv.writer(f)
        writer.writerow(['word'])
        for word in sorted(words):
            writer.writerow([word])


save_csv(masculine, masc_file)
save_csv(feminine, fem_file)
save_csv(neuter, neut_file)
