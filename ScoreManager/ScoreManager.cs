using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ScoreManager {
    /// <summary>
    /// 成績の処理を担当するクラス
    /// </summary>
    internal class ScoreManager {
        #region フィールド・定数
        private List<StudentScore> FStudentScores = new List<StudentScore>();

        private const string C_RegexPatternOfName = @"^[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}a-zA-Z]+$";
        private const string C_RegexPatternOfSubject = @"^[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}]+$";
        private const string C_RegexPatternOfScoreText = @"^(100|[1-9]?[0-9])$";

        private const int C_PassingScore = 60;

        private static readonly Encoding C_EncodingShiftJIS = Encoding.GetEncoding("shift_jis");
        #endregion

        #region public メソッド（公開機能）
        /// <summary>
        /// CSVファイルを読み込み、有効な成績をリストに追加する
        /// </summary>
        /// <param name="vFilePath">CSVファイルパス</param>
        /// <param name="vStatus">メソッドの終了状態</param>
        /// <returns>今後の処理継続の是非</returns>
        public bool TryLoadCSV(string vFilePath, out LoadCSVStatusEnum vStatus) {
            if (!File.Exists(vFilePath)) {
                vStatus = LoadCSVStatusEnum.FileNotFound;
                return false;
            }
            using (var wReader = new StreamReader(vFilePath, Encoding.UTF8)) {
                while (!wReader.EndOfStream) {
                    string wLine = wReader.ReadLine();

                    if (string.IsNullOrWhiteSpace(wLine) || wLine.TrimStart().StartsWith("#")) {
                        continue;
                    }
                    AddValidatedScoreToList(wLine);
                }
            }
            int wValidScoreCount = FStudentScores.Count;
            if (wValidScoreCount == 0) {
                vStatus = LoadCSVStatusEnum.NoValidScore;
                return false;
            }
            Console.WriteLine($"{wValidScoreCount} 件のデータを読み込みました。");
            vStatus = LoadCSVStatusEnum.Success;
            return true;
        }

        /// <summary>
        /// 成績一覧を表示する
        /// </summary>
        public void DisplayAllScores() {
            if (FStudentScores.Count == 0) {
                Console.WriteLine("表示する成績がありません。");
                return;
            }
            DisplayScores(FStudentScores);
        }

        /// <summary>
        /// 全教科の平均点を表示する
        /// </summary>
        public void DisplayOverallAverageScore() {
            if (FStudentScores.Count == 0) {
                Console.WriteLine("平均点を計算する成績がありません。");
                return;
            }
            double wOverallAverageScore = CalcOverallAverageScore();
            Console.WriteLine($"平均点: {wOverallAverageScore:F2}");
        }

        /// <summary>
        /// 各教科の平均点を表示する
        /// </summary>
        public void DisplaySubjectAverageScores() {
            if (FStudentScores.Count == 0) {
                Console.WriteLine("平均点を計算する成績がありません。");
                return;
            }
            Dictionary<string, double> wSubjectAverageScores = CalcSubjectAverageScores();
            int wMaxSubjectDisplayWidth = wSubjectAverageScores.Max(x => CalcDisplayWidth(x.Key));
            int wMaxScoreDisplayWidth = wSubjectAverageScores.Max(x => CalcDisplayWidth(x.Value.ToString("F2")));
            foreach (KeyValuePair<string, double> wSubjectAverageScore in wSubjectAverageScores) {
                string wOutputLine = CreateAverageOutputLine(wSubjectAverageScore.Key, wSubjectAverageScore.Value, wMaxSubjectDisplayWidth, wMaxScoreDisplayWidth);
                Console.WriteLine(wOutputLine);
            }
        }

        /// <summary>
        /// 合格者の成績一覧を表示する
        /// </summary>
        public void DisplayPassingScores() {
            if (FStudentScores.Count == 0) {
                Console.WriteLine("合格を判定する成績がありません。");
                return;
            }
            List<StudentScore> wPassingScores = GetAboveBorderScores(C_PassingScore);
            int wPassingStudentCount = wPassingScores.Select(x => x.Name).Distinct().Count();
            if (wPassingStudentCount == 0) {
                Console.WriteLine("合格点以上の成績はありません。");
                return;
            }
            Console.WriteLine($"合格者: {wPassingStudentCount} 人");
            DisplayScores(wPassingScores);
        }

        /// <summary>
        /// 指定点数以上の成績一覧を表示する
        /// </summary>
        /// <param name="vBorderText">指定点数の文字列</param>
        public void DisplayAboveBorderScores(string vBorderText) {
            if (FStudentScores.Count == 0) {
                Console.WriteLine("判定する成績がありません。");
                return;
            }
            if (string.IsNullOrWhiteSpace(vBorderText) || !Regex.IsMatch(vBorderText, C_RegexPatternOfScoreText)) {
                Console.WriteLine("点数が不正です。");
                Console.WriteLine("0～100の半角整数で入力してください。");
                return;
            }
            int wBorder = int.Parse(vBorderText);
            List<StudentScore> wAboveBorderScores = GetAboveBorderScores(wBorder);
            int wAboveBorderStudentCount = wAboveBorderScores.Select(x => x.Name).Distinct().Count();
            if (wAboveBorderStudentCount == 0) {
                Console.WriteLine($"{wBorder} 点以上の成績はありません。");
                return;
            }
            Console.WriteLine($"{wBorder} 点以上の生徒: {wAboveBorderStudentCount} 人");
            DisplayScores(wAboveBorderScores);
        }

        /// <summary>
        /// 科目名でフィルタをかけた成績を表示する
        /// </summary>
        /// <param name="vSubject">フィルタの科目名</param>
        public void DisplaySubjectFilteredScores(string vSubject) {
            if (FStudentScores.Count == 0) {
                Console.WriteLine("フィルタをかける成績がありません。");
                return;
            }
            if (string.IsNullOrWhiteSpace(vSubject)) {
                Console.WriteLine("科目名が指定されていません。");
                return;
            }
            List<StudentScore> wSubjectFilteredScores = GetSubjectFilteredScores(vSubject);
            if (wSubjectFilteredScores.Count == 0) {
                Console.WriteLine($"{vSubject} の成績は存在しません。");
                return;
            }
            Console.WriteLine($"{vSubject} の成績一覧");
            DisplayScores(wSubjectFilteredScores);
        }

        /// <summary>
        /// 有効な成績をCSVファイルに出力する
        /// </summary>
        /// <param name="vFilePath">CSVファイルパス</param>
        public void ExportCSV(string vFilePath) {
            try {
                using (var wWriter = new StreamWriter(vFilePath, append: false, Encoding.UTF8)) {
                    wWriter.WriteLine("#Name,Subject,Score");
                    foreach (var wStudentScore in FStudentScores) {
                        wWriter.WriteLine($"{wStudentScore.Name},{wStudentScore.Subject},{wStudentScore.Score}");
                    }
                }
                Console.WriteLine($"CSV出力完了: {vFilePath}");
            } catch (DirectoryNotFoundException) {
                Console.WriteLine("出力先のフォルダーが見つかりません。");
            } catch (UnauthorizedAccessException) {
                Console.WriteLine("ファイルの書き込み権限がありません。");
                Console.WriteLine("ファイルの読み取り専用設定などを確認してください。");
            } catch (IOException) {
                Console.WriteLine("ファイルへの書き込みに失敗しました。");
                Console.WriteLine("ファイルが開かれていないか確認してください。");
            }
        }
        #endregion

        #region private メソッド（内部処理、ヘルパー）
        /// <summary>
        /// 成績をバリデートし、有効な成績をリストに追加する
        /// </summary>
        /// <param name="vLine">CSVの1行</param>
        private void AddValidatedScoreToList(string vLine) {
            string[] wItems = vLine.Split(',');
            if (wItems.Length != 3 || wItems.Any(x => string.IsNullOrWhiteSpace(x))) {
                Console.WriteLine($"不正な行（項目数不正）: {vLine}");
                return;
            }
            string wName = wItems[0].Trim();
            if (!Regex.IsMatch(wName, C_RegexPatternOfName)) {
                Console.WriteLine($"名前が不正: {wName}");
                return;
            }
            string wSubject = wItems[1].Trim();
            if (!Regex.IsMatch(wSubject, C_RegexPatternOfSubject)) {
                Console.WriteLine($"科目が不正: {wSubject}");
                return;
            }
            string wScoreText = wItems[2].Trim();
            if (!Regex.IsMatch(wScoreText, C_RegexPatternOfScoreText)) {
                Console.WriteLine($"成績が不正: {wScoreText}");
                return;
            }
            var wStudentScore = new StudentScore(wName, wSubject, int.Parse(wScoreText));
            FStudentScores.Add(wStudentScore);
        }

        /// <summary>
        /// リストに含まれる成績を一覧表示する
        /// </summary>
        /// <param name="vStudentScores">成績のリスト</param>
        private void DisplayScores(List<StudentScore> vStudentScores) {
            int wMaxNameDisplayWidth = vStudentScores.Max(x => CalcDisplayWidth(x.Name));
            int wMaxSubjectDisplayWidth = vStudentScores.Max(x => CalcDisplayWidth(x.Subject));
            int wMaxScoreDisplayWidth = vStudentScores.Max(x => CalcDisplayWidth(x.Score.ToString()));
            foreach (var wStudentScore in vStudentScores) {
                string wOutputLine = CreateScoreOutputLine(wStudentScore, wMaxNameDisplayWidth, wMaxSubjectDisplayWidth, wMaxScoreDisplayWidth);
                Console.WriteLine(wOutputLine);
            }
        }

        /// <summary>
        /// 成績1行の出力文を作成する
        /// </summary>
        /// <param name="vStudentScore">成績データ</param>
        /// <param name="vNameDisplayWidth">名前の表示幅</param>
        /// <param name="vSubjectDisplayWidth">科目の表示幅</param>
        /// <param name="vScoreDisplayWidth">点数の表示幅</param>
        /// <returns>成績1行の出力文</returns>
        private string CreateScoreOutputLine(StudentScore vStudentScore, int vNameDisplayWidth, int vSubjectDisplayWidth, int vScoreDisplayWidth) {
            string[] wEachItem = { PadRightByDisplayWidth(vStudentScore.Name, vNameDisplayWidth),
                                   PadRightByDisplayWidth(vStudentScore.Subject, vSubjectDisplayWidth),
                                   PadLeftByDisplayWidth(vStudentScore.Score.ToString(), vScoreDisplayWidth) };
            return string.Join(" | ", wEachItem);
        }

        /// <summary>
        /// 指定された画面表示幅になるように、半角スペースを追加して文字列を左詰めする
        /// </summary>
        /// <param name="vText">左詰めする文字列</param>
        /// <param name="vTextDisplayWidth">画面表示幅</param>
        /// <returns>空白で左詰めされた文字列</returns>
        private string PadRightByDisplayWidth(string vText, int vTextDisplayWidth)
            => vText + new string(' ', vTextDisplayWidth - CalcDisplayWidth(vText));

        /// <summary>
        /// 指定された画面表示幅になるように、半角スペースを追加して文字列を右詰めする
        /// </summary>
        /// <param name="vText">右詰めする文字列</param>
        /// <param name="vTextDisplayWidth">画面表示幅</param>
        /// <returns>空白で右詰めされた文字列</returns>
        private string PadLeftByDisplayWidth(string vText, int vTextDisplayWidth)
            => new string(' ', vTextDisplayWidth - CalcDisplayWidth(vText)) + vText;

        /// <summary>
        /// 表示する時、半角何文字分の幅が必要かを計算する
        /// </summary>
        /// <param name="vText">調べたい文字列</param>
        /// <returns>画面表示時に必要な幅（半角換算）</returns>
        private int CalcDisplayWidth(string vText)
            => C_EncodingShiftJIS.GetByteCount(vText);

        /// <summary>
        /// 全教科の平均点を計算する
        /// </summary>
        /// <returns>全教科の平均点。成績0件時は 0.0</returns>
        private double CalcOverallAverageScore()
            => FStudentScores.Count == 0 ? 0.0 :  FStudentScores.Average(x => x.Score);

        /// <summary>
        /// 各教科の平均点を計算する
        /// </summary>
        /// <returns>科目名と平均点の辞書。成績0件時は空の辞書</returns>
        private Dictionary<string, double> CalcSubjectAverageScores()
            => FStudentScores.Count == 0
                ? new Dictionary<string, double>()
                : FStudentScores.GroupBy(x => x.Subject).ToDictionary(x => x.Key, x => x.Average(y => y.Score));

        /// <summary>
        /// 平均点1行の出力文を作成する
        /// </summary>
        /// <param name="vSubject">科目名</param>
        /// <param name="vScore">平均点</param>
        /// <param name="vSubjectDisplayWidth">科目の表示幅</param>
        /// <param name="vScoreDisplayWidth">平均点の表示幅</param>
        /// <returns>平均点1行の出力文</returns>
        private string CreateAverageOutputLine(string vSubject, double vScore, int vSubjectDisplayWidth, int vScoreDisplayWidth) {
            string[] wEachItem = { PadRightByDisplayWidth(vSubject, vSubjectDisplayWidth),
                                   PadLeftByDisplayWidth(vScore.ToString("F2"), vScoreDisplayWidth) };
            return string.Join(": ", wEachItem);
        }

        /// <summary>
        /// 指定点数以上の成績を取得する
        /// </summary>
        /// <param name="vBorderScore">指定点数</param>
        /// <returns>指定点数以上の成績リスト</returns>
        private List<StudentScore> GetAboveBorderScores(int vBorderScore)
            => FStudentScores.Where(x => x.Score >= vBorderScore).ToList();

        /// <summary>
        /// 科目名でフィルタをかけた成績を取得する
        /// </summary>
        /// <param name="vSubject">フィルタの科目名</param>
        /// <returns>フィルタ後の成績リスト</returns>
        private List<StudentScore> GetSubjectFilteredScores(string vSubject)
            => FStudentScores.Where(x => string.Equals(vSubject, x.Subject, StringComparison.OrdinalIgnoreCase)).ToList();
        #endregion
    }
}