import pandas as pd
#Ensures the data generated follows the Adj, Subject Noun, Object Noun, Verb format
#Ensures proper error tags were applied
def is_valid_row(row):
    tokens = row["incorrect"].split()
    tags = row["tags"].split()
    correct = row["correct"].split()

    #Ensures data contains 4 tags
    if len(tokens) != 4 or len(tags) != 4 or len(correct) != 4:
        return False

    for i, (tok, tag, corr) in enumerate(zip(tokens, tags, correct)):
        if tag == "$KEEP":
            continue

        #Checks token types are in correct positions
        if i == 0 and not tag.startswith("$ADJ"):
            return False
        elif i == 1:
            if not tag.startswith("$NOUN"):
                return False
            #First noun must either be nominative, or the tag must contain a -n to signify error
            if "$NOUN_CASE" in tag:
                if not tag.endswith("-n"):
                    return False
        elif i == 2:
            if not tag.startswith("$NOUN"):
                return False
            #First noun must either be accusative, or the tag must contain a -a to signify error
            if "$NOUN_CASE" in tag:
                if not tag.endswith("-a"):  # We want the corrected case to be accusative
                    return False
        elif i == 3:
            if not tag.startswith("$VERB"):
                return False
            #Initially data contained all person types, however since a noun is a subject, this was changed to third person
            #Ensures no data remains which wants to change the tag to first or second
            if tag.startswith("$VERB_PERSON"):
                try:
                    correct_person = tag.split("-")[1]
                    if correct_person != "3":
                        return False
                except IndexError:
                    return False
    return True



#Loads and cleans the data
df = pd.read_csv("latin_tagged_dataset.csv")
original_len = len(df)
df_clean = df[df.apply(is_valid_row, axis=1)]
removed = original_len - len(df_clean)

#Saves new dataset
df_clean.to_csv("latin_tagged_dataset.csv", index=False)
print(f"Removed {removed} invalid rows. {len(df_clean)} remaining.")
