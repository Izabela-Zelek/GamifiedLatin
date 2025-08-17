import pandas as pd
import matplotlib.pyplot as plt
#Using generated evaluation CSV files, creates graphs for easy understanding of results
files = {
    "Form A": "questionnaire_eval_form_A.csv",
    "Form B": "questionnaire_eval_form_B.csv",
    "Form C": "questionnaire_eval_form_C.csv"
}

group_average = []
individual_scores = []

#Extracts information
for form_name, file_path in files.items():
    df = pd.read_csv(file_path)
    df.columns = df.columns.str.strip()

    group_df = df[df["Group:"].notna() & df["mean"].notna()].copy()
    group_df = group_df.rename(columns={"mean": "Score (%)"})

    group_df["Group_short"] = group_df["Group:"].str.extract(r"Group\s*([AB])")
    group_df["Form"] = form_name
    group_average.append(group_df[["Group_short", "Score (%)", "Form"]])

    indiv_df = df[df["Name:"].notna() & df["Score (%)"].notna()].copy()
    indiv_df = indiv_df.rename(columns={"Name:": "Name"})
    indiv_df["Group_short"] = indiv_df["Group:"].str.extract(r"Group\s*([AB])")
    indiv_df["Form"] = form_name
    individual_scores.append(indiv_df[["Name", "Group_short", "Score (%)", "Form"]])

group_average_df = pd.concat(group_average, ignore_index=True)
all_individuals_df = pd.concat(individual_scores, ignore_index=True)

#Group averages
plt.figure(figsize=(6,4))
for group in group_average_df["Group_short"].unique():
    subset = group_average_df[group_average_df["Group_short"] == group].sort_values("Form")
    plt.plot(subset["Form"], subset["Score (%)"], marker="o", label=f"Group {group}")
plt.title("Mean Scores by Group")
plt.ylabel("Score (%)")
plt.ylim(0, 100)
plt.legend()
plt.grid(True)

#Removes duplicate group names from the legends
handles, labels = plt.gca().get_legend_handles_labels()
by_label = dict(zip(labels, handles))
plt.legend(by_label.values(), by_label.keys())

plt.show()

# Group A individual scores
plt.figure(figsize=(8,5))
group_a_df = all_individuals_df[all_individuals_df["Group_short"] == "A"]
for name in group_a_df["Name"].unique():
    subset = group_a_df[group_a_df["Name"] == name].sort_values("Form")
    plt.plot(subset["Form"], subset["Score (%)"], marker="o", alpha=0.6)
plt.title("Group A: Individual Scores")
plt.ylabel("Score (%)")
plt.ylim(0, 100)
plt.grid(True)
plt.show()

# Group B individual scores
plt.figure(figsize=(8,5))
group_b_df = all_individuals_df[all_individuals_df["Group_short"] == "B"]
for name in group_b_df["Name"].unique():
    subset = group_b_df[group_b_df["Name"] == name].sort_values("Form")
    plt.plot(subset["Form"], subset["Score (%)"], marker="o", alpha=0.6)
plt.title("Group B: Individual Scores")
plt.ylabel("Score (%)")
plt.ylim(0, 100)
plt.grid(True)
plt.show()
