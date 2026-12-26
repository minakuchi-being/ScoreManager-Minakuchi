namespace ScoreManager {
    /// <summary>
    /// 成績データ
    /// </summary>
    internal class StudentScore {
        /// <summary>
        /// 生徒名
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 科目名
        /// </summary>
        public string Subject { get; set; }

        /// <summary>
        /// 点数
        /// </summary>
        public int Score { get; set; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="vName">生徒名</param>
        /// <param name="vSubject">科目名</param>
        /// <param name="vScore">点数</param>
        public StudentScore(string vName, string vSubject, int vScore) {
            this.Name = vName;
            this.Subject = vSubject;
            this.Score = vScore;
        }
    }
}