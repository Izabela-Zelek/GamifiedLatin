import pandas as pd
#Grades the performance of the participants, summarizes the results

#file_path = "Latin Questionnaire A (Responses) - Form Responses 1.csv" 
file_path = "Latin Questionnaire B (Responses) - Form Responses 1.csv" 
#file_path = "Latin Questionnaire C (Responses) - Form Responses 1.csv" 
df = pd.read_csv(file_path)

title_columns = ["Timestamp", "Score", "Name:", "Group:"]
question_columns = [col for col in df.columns if col not in title_columns]

answer_key = df[df["Name:"].str.upper() == "ANSWERS"].iloc[0]
responses = df[df["Name:"].str.upper() != "ANSWERS"].copy()

def calculate_score(row):
    return sum(row[q] == answer_key[q] for q in question_columns)

responses["Correct"] = responses.apply(calculate_score, axis=1)
responses["Total"] = len(question_columns)
responses["Score (%)"] = (responses["Correct"] / responses["Total"]) * 100

group_scores = responses.groupby("Group:")["Score (%)"].agg(["mean", "count"]).reset_index()

question_stats = {
    "Question": [],
    "Correct Count": [],
    "Incorrect Count": [],
    "Correct %": []
}

for q in question_columns:
    correct = sum(responses[q] == answer_key[q])
    incorrect = len(responses) - correct
    question_stats["Question"].append(q)
    question_stats["Correct Count"].append(correct)
    question_stats["Incorrect Count"].append(incorrect)
    question_stats["Correct %"].append(correct / len(responses) * 100)

question_stats_df = pd.DataFrame(question_stats)

#Best and worst correctly answered questions
most_correct = question_stats_df.sort_values("Correct %", ascending=False).head(5)
least_correct = question_stats_df.sort_values("Correct %").head(5)

best_and_worst = pd.concat(
    [most_correct.reset_index(drop=True), least_correct.reset_index(drop=True)],
    axis=1
)

best_cols = ['Best: ' + col for col in most_correct.columns]
worst_cols = ['Worst: ' + col for col in least_correct.columns]
best_and_worst.columns = best_cols + worst_cols

sections = []

def add_section(title, df_section):
    header = pd.DataFrame([[title] + [None] * (df_section.shape[1] - 1)], columns=df_section.columns)
    sections.append(header)
    sections.append(df_section)

add_section("Individual Scores", responses[["Name:", "Group:", "Score (%)"]])
add_section("Group Averages", group_scores)
add_section("Question Stats", question_stats_df)
add_section("Top 5 Best vs Worst Answered", best_and_worst)

#Concatenates with NaN for readability
eval = pd.concat(sections, ignore_index=True)

# eval.to_csv("questionnaire_eval_form_A.csv", index=False)
# print("Results exported to 'questionnaire_eval_form_A.csv'")

eval.to_csv("questionnaire_eval_form_B.csv", index=False)
print("Results exported to 'questionnaire_eval_form_B.csv'")

# eval.to_csv("questionnaire_eval_form_C.csv", index=False)
# print("Results exported to 'questionnaire_eval_form_C.csv'")