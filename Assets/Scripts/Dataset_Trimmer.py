import pandas as pd
import collections
#Ensures an even distribution of each error tag in dataset
#Excluding KEEP
TARGET_COUNT = 1000
CSV = "latin_tagged_dataset.csv"

#Loads dataset
df = pd.read_csv(CSV)

tag_counts = collections.defaultdict(int)

filtered_rows = []

for idx, row in df.iterrows():
    tag_string = row["tags"]

    if pd.isna(tag_string):
        continue

    tags = tag_string.split()
    error_tags = [tag for tag in tags if tag != "$KEEP"]

    #Saves row if the count for each tag in the tags column is is below the limit
    if all(tag_counts[tag] < TARGET_COUNT for tag in error_tags):
        for tag in error_tags:
            tag_counts[tag] += 1
        filtered_rows.append(row)

#Saves new trimmed dataset
trimmed_df = pd.DataFrame(filtered_rows)
trimmed_df.to_csv(CSV, index=False)

print(f"Dataset saved to {CSV}")
print("\nFinal tag counts:")
for tag, count in sorted(tag_counts.items()):
    print(f"{tag}: {count}")
