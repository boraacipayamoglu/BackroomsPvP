using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class PuzzleMappingChecks
    {
        [MenuItem("BackroomsPvP/Checks/Run Puzzle Mapping Checks")]
        public static void Run()
        {
            Require(PuzzleMapping.Count == 720, "Expected all 10 * 9 * 8 distinct-digit mappings.");
            string[] symbols = ReadSymbols(PuzzleMapping.SymbolText);
            Require(string.Join("", symbols) == "+X=+", "Room 1 must read plus, X, equals, plus.");
            var answers = new HashSet<string>(StringComparer.Ordinal);
            int leadingZeroAnswers = 0;
            for (int id = 0; id < PuzzleMapping.Count; id++)
            {
                string answer = PuzzleMapping.Answer(id);
                Require(answer != null && answer.Length == 4, "Answer length at mapping " + id);
                var digits = new HashSet<char>();
                foreach (char digit in answer)
                {
                    Require(digit >= '0' && digit <= '9', "Answer must contain ASCII digits at mapping " + id);
                    digits.Add(digit);
                }
                Require(answer[0] == answer[3] && digits.Count == 3, "Repeated symbol or distinct digits at mapping " + id);
                Require(answers.Add(answer), "Duplicate answer at mapping " + id);
                if (answer[0] == '0') leadingZeroAnswers++;

                string translation = PuzzleMapping.TranslationText(id);
                var key = ReadTranslation(translation);
                var decoded = new StringBuilder(4);
                foreach (string symbol in symbols) decoded.Append(key[symbol]);
                Require(decoded.ToString() == answer, "Displayed clues do not decode to the answer at mapping " + id);
                Require(PuzzleMapping.Answer(id) == answer && PuzzleMapping.TranslationText(id) == translation,
                    "Mapping is not deterministic at ID " + id);
            }
            Require(answers.Count == 720 && leadingZeroAnswers == 72, "Mapping coverage or leading-zero preservation.");

            int[] knownIds = { 0, 7, 8, 71, 72, 538, 719 };
            string[] knownAnswers = { "0120", "0190", "0210", "0980", "1021", "7427", "9879" };
            for (int i = 0; i < knownIds.Length; i++)
                Require(PuzzleMapping.Answer(knownIds[i]) == knownAnswers[i], "Known mapping ID " + knownIds[i]);

            foreach (int invalid in new[] { -1, int.MinValue, PuzzleMapping.Count, int.MaxValue })
            {
                ExpectOutOfRange(() => PuzzleMapping.Answer(invalid), "Answer", invalid);
                ExpectOutOfRange(() => PuzzleMapping.TranslationText(invalid), "TranslationText", invalid);
            }
            Debug.Log("[BPVP-PUZZLE-CHECKS] PASS: 720 unique mappings independently decoded from displayed clues; " +
                "72 leading-zero answers, seven known vectors, determinism and eight invalid-ID calls.");
        }

        public static void CheckWiring()
        {
            var terminal = UnityEngine.Object.FindAnyObjectByType<RoomCodeTerminal>();
            var symbolObject = GameObject.Find("Room 1 symbol clue text");
            var translationObject = GameObject.Find("Room 2 translation key text");
            Require(terminal != null && symbolObject != null && translationObject != null, "Puzzle scene objects missing.");
            var symbolLabel = symbolObject.GetComponent<TextMesh>();
            var translationLabel = translationObject.GetComponent<TextMesh>();
            Require(symbolLabel != null && translationLabel != null && terminal.TranslationLabel == translationLabel,
                "Terminal must update the existing Room 2 translation label.");
            Require(symbolLabel.text == PuzzleMapping.SymbolText, "Room 1 symbol clue differs from the fixed symbol order.");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BackroomsPvP/Materials/WorldLabel.shader");
            Require(shader != null, "World-label depth shader missing.");
            foreach (var label in new[] { symbolLabel, translationLabel })
            {
                var depthLabel = label.GetComponent<WorldLabel>();
                Require(depthLabel != null && depthLabel.DepthShader == shader, "Puzzle clue lost its depth-tested label setup.");
            }
            Debug.Log("[BPVP-PUZZLE-WIRING] PASS: existing Room 2 label wired, fixed Room 1 sequence and both depth shaders preserved.");
        }

        private static string[] ReadSymbols(string text)
        {
            foreach (string line in text.Split('\n'))
            {
                string trimmed = line.Trim();
                if (Regex.IsMatch(trimmed, @"^[+X=](?:\s+[+X=]){3}$"))
                    return Regex.Split(trimmed, @"\s+");
            }
            throw new InvalidOperationException("Puzzle checks: no four-symbol clue line.");
        }

        private static Dictionary<string, char> ReadTranslation(string text)
        {
            var key = new Dictionary<string, char>(StringComparer.Ordinal);
            foreach (string line in text.Split('\n'))
            {
                var match = Regex.Match(line.Trim(), @"^([+X=]) means ([0-9])$");
                if (!match.Success) continue;
                Require(!key.ContainsKey(match.Groups[1].Value), "Duplicate symbol in displayed translation.");
                key.Add(match.Groups[1].Value, match.Groups[2].Value[0]);
            }
            Require(key.Count == 3 && key.ContainsKey("+") && key.ContainsKey("X") && key.ContainsKey("="),
                "Displayed translation must define all three symbols exactly once.");
            Require(new HashSet<char>(key.Values).Count == 3, "Displayed translation digits must be distinct.");
            return key;
        }

        private static void ExpectOutOfRange(Func<string> operation, string name, int id)
        {
            try { operation(); }
            catch (ArgumentOutOfRangeException) { return; }
            throw new InvalidOperationException("Puzzle checks: " + name + " accepted invalid ID " + id);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Puzzle checks: " + message);
        }
    }
}
