import random
import os
import pandas as pd
from cltk import NLP
from cltk.morphology.lat import CollatinusDecliner
import collections
#Creates a grammatically correct sentence, chooses a random error to inject, applies error tags, uses error to create an incorrect sentence
#Saves correct sentence, error tags, and incorrect sentence as data
#Allows for specific count of each tag

#Initialising CLTK Latin NLP 
nlp = NLP(language="lat", suppress_banner=True)
decliner = CollatinusDecliner()

CSV_PATH = "latin_words_class.csv"
df_latin = pd.read_csv(CSV_PATH)

#Noun, Verb and Adj extraction from saved csv file
nouns = [noun for noun in df_latin["noun"].dropna() if noun]
adjectives = [adj for adj in df_latin["adj"].dropna() if adj]
verbs = [verb for verb in df_latin["verb"].dropna() if verb]

numbers = ["singular", "plural"]
tenses = ["present", "imperfect", "future","perfect","pluperfect","future perfect"]

#Counts number for the tags already in the dataset
def count_existing_tags(csv_file):
    if not os.path.exists(csv_file):
        return {}

    df = pd.read_csv(csv_file)
    tag_counts = collections.defaultdict(int)

    for tag_string in df["tags"]:
        if pd.isna(tag_string):
            continue
        tags = tag_string.split()
        for tag in tags:
            if tag != "$KEEP":
                tag_counts[tag] += 1
    return tag_counts

#Removes an unfound word from the csv file and the dataframe
def remove_word_from_csv(word, column_name, path):
    df = pd.read_csv(path)
    df[column_name] = df[column_name].apply(lambda x: None if x == word else x)
    df.to_csv(path, index=False)

#Upon declining the word with Collatinus, takes first letter from given code and calls appropriate function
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
    cases = {'n': 'nominative (subject)', 'a': 'accusative (object)', 'g': 'genitive (possession)', 'd': 'dative (indirect object)', 'b': 'ablative (means/by)'}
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

#Upon given a word, analyses and returns inflected forms
def get_form(lemma, pos, features):
    forms = []
    try:
        results = decliner.decline(lemma)
        #If no results are found, word is useless and is removed
        if not results:
            print(f"[get_form] No results returned for: {lemma} - removing")
            if pos == "NOUN":
                if lemma in nouns:
                    nouns.remove(lemma)
                    remove_word_from_csv(lemma, "noun", CSV_PATH)
            elif pos == "ADJ":
                if lemma in adjectives:
                    adjectives.remove(lemma)
                    remove_word_from_csv(lemma, "adj", CSV_PATH)
            elif pos == "VERB":
                if lemma in verbs:
                    verbs.remove(lemma)
                    remove_word_from_csv(lemma, "verb", CSV_PATH)
            return []
    except Exception as e:
        print(f"[get_form] Error declining {lemma}: {e} — removing.")
        if pos == "NOUN":
            if lemma in nouns:
                nouns.remove(lemma)
                remove_word_from_csv(lemma, "noun", CSV_PATH)
        elif pos == "ADJ":
            if lemma in adjectives:
                adjectives.remove(lemma)
                remove_word_from_csv(lemma, "adj", CSV_PATH)
        elif pos == "VERB":
            if lemma in verbs:
                verbs.remove(lemma)
                remove_word_from_csv(lemma, "verb", CSV_PATH)
        return []

    for result in results:
        form, code = result
        info = parse_code(code)

        #If word is noun or adj, checks it is in desired number(singular/plural), case (nominative (subject)/accusative (object)), and gender (feminine, masculine, neuter) (only in adj)
        if pos in ["NOUN", "ADJ"]:
            if  features.get("number") == info.get("number") and features.get("case") == info.get("case"):
                if pos in "ADJ":
                    if info.get("gender") == features.get("gender"):
                        forms.append(form)
                else:    
                    forms.append(form)
        #If word is verb, checks it is in desired tense (present/past/...), person (first/second/third), and number(singular/plural)
        elif pos == "VERB" and info.get("part_of_speech") == "verb":
            if features.get("tense") == info.get("tense") and features.get("person") == info.get("person") and features.get("number") == info.get("number"):
                forms.append(form)

    print(forms)
    return forms

#Generated a Latin sentence using noun,verb, adj list
def generate_sentence():
    
    #5 attempts to generate sentence
    for _ in range(5):
        #Randomly selects words from each list
        #These sentences are not meant to be sensical, just grammatically sound
        subj = random.choice(nouns)
        obj = random.choice(nouns)
        adj = random.choice(adjectives)
        verb = random.choice(verbs)

        #Selects random number and tense for sentence, person is always third due to chosen sentence format
        number = random.choice(numbers)
        person = "third"
        tense = random.choice(tenses)

        #Analyses the subject noun to grab gender, needed for grammar correction
        temp = nlp.analyze(subj).morphosyntactic_features
       
        try:
            gender = repr(temp[0]['Gender'][0])
        except Exception:
            gender = ""

        print(f"Generating sentence with subj='{subj}', obj='{obj}', adj='{adj}', verb='{verb}', number='{number}', person='{person}', tense='{tense}'")

        #For the following code, grabs proper form of each word to allow for proper grammatical rules
        #Removes word if no suitable form was found then retries sentence generation

        subj_form = get_form(subj, "NOUN", {"case": "nominative (subject)", "number": number})
        if not subj_form:
            print(f"Missing subj form for '{subj}'. Removing from dict")
            remove_word_from_csv(subj, "noun", CSV_PATH)
            if subj in nouns:
                nouns.remove(subj)
            continue

        obj_form = get_form(obj, "NOUN", {"case": "accusative (object)", "number": number})
        if not obj_form:
            print(f"Missing obj form for '{obj}'. Removing from dict")
            remove_word_from_csv(obj, "noun", CSV_PATH)
            if obj in nouns:
                nouns.remove(obj)
            continue
        
        #Checks if given gender is available, if not, tries new gender
        #Stops viable adjectives from being removed if only one gender is missing
        adj_form = get_form(adj, "ADJ", {"case": "nominative (subject)", "number": number, "gender": gender})
        if not adj_form:
            print(f"First check failed for adjective '{adj}' with gender '{gender}', checking fallback genders...")
            fallback_genders = [g for g in ["masculine", "feminine", "neuter"] if g != gender]
            valid = False
            for g in fallback_genders:
                test_forms = get_form(adj, "ADJ", {"case": "nominative (subject)", "number": number, "gender": g})
                if test_forms:
                    print(f"Adjective '{adj}' is valid with fallback gender '{g}' — not removing.")
                    adj_form = test_forms
                    valid = True
                    break
            if not valid:
                print(f"Adjective '{adj}' failed all gender checks. Removing.")
                remove_word_from_csv(adj, "adj", CSV_PATH)
                if adj in adjectives:
                    adjectives.remove(adj)
                continue

        verb_form = get_form(verb, "VERB", {"tense": tense, "person": person, "number": number})
        if not verb_form:
            print(f"Missing verb form for '{verb}'. Removing from dict")
            remove_word_from_csv(verb, "verb", CSV_PATH)
            if verb in verbs:
                verbs.remove(verb)
            continue

        if all([adj_form, subj_form, obj_form, verb_form]):
            tokens = [adj_form[0], subj_form[0], obj_form[0], verb_form[0]]
            sentence = " ".join(tokens)
            print(f"Generated sentence: {sentence}")
            return sentence

    if not all([adj_form, subj_form, obj_form, verb_form]):
        print("One or more required forms were missing at final step. Skipping sentence.")
        return None

#Injects error into randomly selected word
def inject_tagged_error(sentence):
    print(f"Injecting error into sentence: {sentence}")
    words = sentence.split()
    tokens = []
    #CLTK analyses each word to extract morphological features
    for word in words:
            entry = nlp.analyze(word)
            tokens.append(entry)

    #Finds all tokens available for token injection
    candidates = []
    for i, tok in enumerate(tokens):
        pos = tok.pos[0] if isinstance(tok.pos, list) else tok.pos  # ensure it's a string
        morpho = tok.morphosyntactic_features

        #If all necessary features are found, added as viable
        if pos in ["NOUN", "ADJ"] and "Case" in repr(morpho) and "Number" in repr(morpho):
            candidates.append((i, pos))
        elif pos == "VERB" and "Person" in repr(morpho) and "Number" in repr(morpho) and "Tense" in repr(morpho):
            candidates.append((i, "VERB"))

    if not candidates:
        print("No modifiable tokens found.")
        return None, None, None

    #Randomly selects which token type to inject error into
    error_type_group = random.choice(["NOUN", "ADJ", "VERB"])
    #Stores viable candidates
    group_candidates = [c for c in candidates if c[1] == error_type_group]
    if not group_candidates:
        print(f"No modifiable tokens found for selected group: {error_type_group}.")
        return None, None, None
    
    #Shuffles through candidates and picks token to inject into. Generates error tag
    random.shuffle(group_candidates)
    for idx, pos_type in group_candidates:
        original_tok = tokens[idx]
        original_word = words[idx]
        features = original_tok.morphosyntactic_features[0]

        wrong_tok = None 
        #All tags in sentence begin as $KEEP before error
        error_tag = "$KEEP"
        modified = False

        if pos_type == "NOUN":
            case = repr(features["Case"][0])
            number = repr(features["Number"][0])
            lemma = original_tok.lemmata

            #CLTL and the CLTK decliner (Collatinus) display case differently. Ensures proper terminology is passed
            if case == "accusative":
                case = "accusative (object)"
            elif case == "nominative":
                case = "nominative (subject)"

            #Randomly choose one error type
            error_type = random.choice(["case", "number"])
            if error_type == "case":
                #As only 2 cases, swaps them to ensure they are wrong. Grabs first wrong form from generated list
                wrong_case = "accusative (object)" if case in "nominative (subject)" else "nominative (subject)"
                new_forms = get_form(lemma[0], "NOUN", {"case": wrong_case, "number": number})
                if new_forms:
                    wrong_tok = new_forms[0]
                    if wrong_case == "accusative (object)":
                        error_tag = f"$NOUN_CASE_a-n"
                    else:
                        error_tag = f"$NOUN_CASE_n-a"
                    modified = True
            elif error_type == "number":
                wrong_number = "plural" if number in "singular" else "singular"
                new_forms = get_form(lemma[0], "NOUN", {"case": case, "number": wrong_number})
                if new_forms:
                    wrong_tok = new_forms[0]
                    if wrong_number == "plural":
                        error_tag = f"$NOUN_NUMBER_p-s"
                    else:
                        error_tag = f"$NOUN_NUMBER_s-p"
                    modified = True

        elif pos_type == "ADJ":
            case = repr(features["Case"][0])
            number = repr(features["Number"][0])
            gender = repr(features["Gender"][0])
            lemma = original_tok.lemmata

            #CLTL and the CLTK decliner (Collatinus) display case differently. Ensures proper terminology is passed
            if case == "accusative":
                case = "accusative (object)"
            elif case == "nominative":
                case = "nominative (subject)"

            error_type = random.choice(["case", "number", "gender"])

            if error_type == "gender":
                #Randomly picks new gender, ensuring its not the correct gender
                wrong_gender = random.choice([g for g in ["masculine", "feminine", "neuter"] if g != gender])
                new_forms = get_form(lemma[0], "ADJ", {"case": case, "number": number, "gender": wrong_gender})
                if new_forms:
                    wrong_tok = new_forms[0]
                    gender_abbr = {"masculine": "m", "feminine": "f", "neuter": "n"}
                    error_tag = f"$ADJ_GENDER_{gender_abbr[wrong_gender]}-{gender_abbr[gender]}"
                    modified = True
            elif error_type == "case":
                wrong_case = "accusative (object)" if case in "nominative (subject)" else "nominative (subject)"
                new_forms = get_form(lemma[0], "ADJ", {"case": wrong_case, "number": number, "gender": gender})
                if new_forms:
                    wrong_tok = new_forms[0]
                    if wrong_case == "accusative (object)":
                        error_tag = f"$ADJ_CASE_a-n"
                    else:
                        error_tag = f"$ADJ_CASE_n-a"
                    modified = True
            elif error_type == "number":
                wrong_number = "plural" if number in "singular" else "singular"
                print(wrong_number)
                new_forms = get_form(lemma[0], "ADJ", {"case": case, "number": wrong_number, "gender": gender})
                if new_forms:
                    wrong_tok = new_forms[0]
                    if wrong_number == "plural":
                        error_tag = f"$ADJ_NUMBER_p-s"
                    else:
                        error_tag = f"$ADJ_NUMBER_s-p"
                    modified = True

        elif pos_type == "VERB":
            tense = repr(features["Tense"][0])
            number = repr(features["Number"][0])
            person = repr(features["Person"][0])
            lemma = original_tok.lemmata

            error_type = random.choice(["number", "person"])

            if error_type == "number":
                wrong_number = "plural" if number in "singular" else "singular"
                print(wrong_number)
                new_forms = get_form(lemma[0], "VERB", {"tense": tense, "number": wrong_number, "person": person})
                if new_forms:
                    wrong_tok = new_forms[0]
                    if wrong_number == "plural":
                        error_tag = f"$VERB_NUMBER_p-s"
                    else:
                        error_tag = f"$VERB_NUMBER_s-p"
                    modified = True
            elif error_type == "person":
                wrong_person = random.choice(["first", "second"])
                new_forms = get_form(lemma[0], "VERB", {"tense": tense, "number": number, "person": wrong_person})
                if new_forms:
                    wrong_tok = new_forms[0]
                    person_abbr = {"first": "1", "second": "2", "third": "3"}
                    error_tag = f"$VERB_PERSON_{person_abbr[wrong_person]}-{person_abbr[person]}"
                    modified = True
        if modified and wrong_tok != original_word:
            break
    else:
        print("Could not find suitable token to inject error.")
        return None, None, None
    
    #Rebuilds sentence
    wrong_tokens = []
    error_tags = []

    for i in range (len(words)):
        if i == idx and modified:
            wrong_tokens.append(wrong_tok)
            error_tags.append(error_tag)
        else:
            wrong_tokens.append(words[i])
            error_tags.append("$KEEP")

    wrong_sentence = " ".join(wrong_tokens)
    tags = " ".join(error_tags)

    print(f"Error injected sentence: {wrong_sentence}")
    print(f"Error tags: {tags}")
    return wrong_sentence, tags, sentence

print("Starting dataset generation...")

output_csv = "latin_tagged_dataset.csv"

#Specifies how much data generated for each tag
target_per_tag = {
    "$NOUN_CASE_a-n": 1000,
    "$NOUN_CASE_n-a": 1000,
    "$NOUN_NUMBER_p-s": 1000,
    "$NOUN_NUMBER_s-p": 1000,
    "$ADJ_CASE_a-n": 1000,
    "$ADJ_NUMBER_p-s": 1000,
    "$ADJ_NUMBER_s-p": 1000,
    "$ADJ_GENDER_m-f": 1000,
    "$ADJ_GENDER_m-n": 1000,
    "$ADJ_GENDER_f-m": 1000,
    "$ADJ_GENDER_f-n": 1400,
    "$ADJ_GENDER_n-m": 1000,
    "$ADJ_GENDER_n-f": 1000,
    "$VERB_NUMBER_p-s": 1000,
    "$VERB_NUMBER_s-p": 1000,
    "$VERB_PERSON_1-3": 1000,
    "$VERB_PERSON_2-3": 1000,
}

#Counts what's already in the dataset
current_counts = count_existing_tags(output_csv)

#Calculates how many are still needed
remaining_per_tag = {
    tag: max(0, target_per_tag[tag] - current_counts.get(tag, 0))
    for tag in target_per_tag
}

max_total = sum(remaining_per_tag.values())
generated = 0

#Generates sentence, if already have enough samples, try again
while generated < max_total:
    sentence = generate_sentence()
    if not sentence:
        continue

    MAX_RETRIES = 5
    attempts = 0
    while attempts < MAX_RETRIES:
        wrong, tags, correct = inject_tagged_error(sentence)
        if wrong and wrong != correct:
            break
        attempts += 1

    if not wrong or wrong == correct:
        continue

    tag_list = tags.split()
    primary_tag = next((tag for tag in tag_list if tag != "$KEEP"), None)

    if not primary_tag:
        continue

    if primary_tag not in target_per_tag:
        print(f"Skipping unexpected tag: {primary_tag}")
        continue

    if current_counts.get(primary_tag, 0) >= target_per_tag[primary_tag]:
        print(f"Already have enough samples for tag: {primary_tag}")
        continue

    new_row = pd.DataFrame([{"incorrect": wrong, "tags": tags, "correct": correct}])
    new_row.to_csv(output_csv, mode='a', header=False, index=False)
    current_counts[primary_tag] = current_counts.get(primary_tag, 0) + 1
    generated += 1
    print(f"Added example {generated}/{max_total} for tag {primary_tag}")