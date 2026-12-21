using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// A single quiz question with one correct and three wrong answers.
    /// </summary>
    [Serializable]
    public class Question
    {
        public const int AnswerCount = 4;

        public string Text;
        public string CorrectAnswer;
        [Tooltip("Exactly three wrong answers. Together with the correct answer they fill the four answer slots.")]
        public string[] WrongAnswers = new string[AnswerCount - 1];
    }

    /// <summary>
    /// List of quiz questions. Questions can be edited in the inspector or imported from a CSV file.
    /// </summary>
    [CreateAssetMenu(fileName = "QuestionSet", menuName = "Quiz Network/Question Set")]
    public class QuestionSet : ScriptableObject
    {
        [Header("Setup")]
        [Tooltip("CSV file with columns: Question, Correct Answer, Wrong Answer, Wrong Answer, Wrong Answer. The first line is a header. Use the context menu to import it.")]
        public TextAsset QuestionsCsv;
        public List<Question> Questions = new List<Question>();

#if UNITY_EDITOR
        [ContextMenu("Import Questions From CSV")]
        private void ImportQuestionsFromCsv()
        {
            if (QuestionsCsv == null)
            {
                Debug.LogWarning("No CSV file assigned.", this);
                return;
            }

            UnityEditor.Undo.RecordObject(this, "Import Questions From CSV");
            Questions.Clear();

            string[] lines = QuestionsCsv.text.Split('\n');

            // The first line is the header
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                List<string> values = ParseCsvLine(line);
                if (values.Count < Question.AnswerCount + 1)
                {
                    Debug.LogWarning($"Skipping CSV line {i + 1}, expected {Question.AnswerCount + 1} values: {line}", this);
                    continue;
                }

                var question = new Question
                {
                    Text = values[0],
                    CorrectAnswer = values[1],
                };

                for (int j = 0; j < question.WrongAnswers.Length; j++)
                {
                    question.WrongAnswers[j] = values[j + 2];
                }

                Questions.Add(question);
            }

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"Imported {Questions.Count} questions.", this);
        }

        // Values can be wrapped in quotes to contain commas, two quotes inside a quoted value stand for one quote character
        private static List<string> ParseCsvLine(string line)
        {
            var values = new List<string>(Question.AnswerCount + 1);
            var value = new StringBuilder();
            bool isInQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char character = line[i];

                if (character == '"')
                {
                    if (isInQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        value.Append('"');
                        i++;
                    }
                    else
                    {
                        isInQuotes = !isInQuotes;
                    }
                }
                else if (character == ',' && isInQuotes == false)
                {
                    values.Add(value.ToString());
                    value.Clear();
                }
                else
                {
                    value.Append(character);
                }
            }

            values.Add(value.ToString());
            return values;
        }
#endif
    }
}
