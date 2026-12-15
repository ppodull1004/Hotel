using System;

namespace Hotel1.Notebook
{
    internal enum CaseEnding { True, Normal, Bad }

    internal sealed class CaseReport
    {
        internal sealed class EvidenceChoice
        {
            internal readonly string Label;
            internal readonly string[] Records;

            internal EvidenceChoice(string label, params string[] records)
            {
                Label = label;
                Records = records;
            }
        }

        internal sealed class Question
        {
            internal readonly string Id;
            internal readonly string Title;
            internal readonly string[] Answers;
            internal readonly EvidenceChoice[] Evidence;
            internal readonly int CorrectAnswer;
            internal readonly int CorrectEvidence;

            internal Question(string id, string title, string[] answers, int answer, int evidence,
                params EvidenceChoice[] choices)
            {
                Id = id;
                Title = title;
                Answers = answers;
                Evidence = choices;
                CorrectAnswer = answer;
                CorrectEvidence = evidence;
            }
        }

        internal readonly struct Score
        {
            internal readonly int Answers;
            internal readonly int Evidence;
            internal readonly CaseEnding Ending;
            internal int Points => (Answers + Evidence) * 10;

            internal Score(int answers, int evidence, bool namedKiller)
            {
                Answers = answers;
                Evidence = evidence;
                Ending = !namedKiller ? CaseEnding.Bad :
                    answers + evidence == Questions.Length * 2 ? CaseEnding.True : CaseEnding.Normal;
            }
        }

        internal static readonly Question[] Questions =
        {
            new Question("Q01", "실제 살인범은 누구인가?",
                new[] { "한도윤", "박정호", "최민석", "이재현" }, 0, 0,
                new EvidenceChoice("401호 결재 서류와 404호 녹취록", "E13", "E17"),
                new EvidenceChoice("202호 협박성 메시지", "E05"),
                new EvidenceChoice("빨래방 세탁물 인계표", "E03")),
            new Question("Q02", "실제 범행 장소는 어디인가?",
                new[] { "202호", "304호", "401호", "404호" }, 3, 1,
                new EvidenceChoice("304호 투숙객 기록", "E01"),
                new EvidenceChoice("403호 증언과 404호 현장 사진", "E15", "E18"),
                new EvidenceChoice("201호 마스터키 지침서", "E08")),
            new Question("Q03", "실제 범행 발생 시각은 언제인가?",
                new[] { "23:10", "23:28경", "23:42", "23:48" }, 1, 2,
                new EvidenceChoice("경찰 신고 시각", "E01", "E12"),
                new EvidenceChoice("차량 출입 기록", "E09"),
                new EvidenceChoice("403호 소음 신고와 녹취록", "E14", "E15", "E17")),
            new Question("Q04", "한도윤의 알리바이는 어떻게 조작되었는가?",
                new[] { "호텔 장부를 위조했다", "이재현과 신분을 바꿨다", "최민석에게 자신의 차량을 운전하게 했다" }, 2, 0,
                new EvidenceChoice("301호 CCTV 자료와 401호 운행 지시서", "E09", "E13"),
                new EvidenceChoice("304호 부검 기록", "E12"),
                new EvidenceChoice("203호 인터뷰 기록", "E06")),
            new Question("Q05", "박정호가 거짓 진술을 한 이유는?",
                new[] { "자신의 살인을 숨기기 위해", "기자의 취재 자료를 훔치기 위해", "가족에 대한 협박 때문에" }, 2, 1,
                new EvidenceChoice("202호 협박 메시지", "E05"),
                new EvidenceChoice("204호 메모와 404호 미제출 진술서", "E07", "E19"),
                new EvidenceChoice("303호 청소 기록", "E11"))
        };

        private readonly int[] _answers = { -1, -1, -1, -1, -1 };
        private readonly int[] _evidence = { -1, -1, -1, -1, -1 };

        internal int AnswerAt(int index) => _answers[index];
        internal int EvidenceAt(int index) => _evidence[index];

        internal bool HasEvidence(int question, int option, Func<string, bool> unlocked)
        {
            foreach (string id in Questions[question].Evidence[option].Records)
            {
                if (!unlocked(id)) return false;
            }
            return true;
        }

        internal void ChooseAnswer(int question, int option)
        {
            if (option >= 0 && option < Questions[question].Answers.Length) _answers[question] = option;
        }

        internal void ChooseEvidence(int question, int option, Func<string, bool> unlocked)
        {
            if (option >= 0 && option < Questions[question].Evidence.Length && HasEvidence(question, option, unlocked))
                _evidence[question] = option;
        }

        internal int CompletedCount(Func<string, bool> unlocked)
        {
            int count = 0;
            for (int i = 0; i < Questions.Length; i++)
                if (_answers[i] >= 0 && _evidence[i] >= 0 && HasEvidence(i, _evidence[i], unlocked)) count++;
            return count;
        }

        internal Score Grade()
        {
            int answers = 0;
            int evidence = 0;
            for (int i = 0; i < Questions.Length; i++)
            {
                if (_answers[i] == Questions[i].CorrectAnswer) answers++;
                if (_evidence[i] == Questions[i].CorrectEvidence) evidence++;
            }
            return new Score(answers, evidence, _answers[0] == Questions[0].CorrectAnswer);
        }
    }
}
