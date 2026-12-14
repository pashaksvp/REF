namespace ReverseGanttChart.Models.Project
{
    /// <summary>
    /// Единственное место, где считается прогресс команды по этапам задачи.
    /// </summary>
    public static class ProgressCalculator
    {
        /// <summary>
        /// Возвращает процент выполненных этапов: от 0 до 100.
        /// Для задачи без этапов возвращает 0.
        /// </summary>
        public static double CalculatePercent(int completedStages, int totalStages)
        {
            return totalStages > 0 ? (double)completedStages / totalStages * 100 : 0;
        }
    }
}
