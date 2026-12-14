namespace ReverseGanttChart.Models.Project
{
    /// <summary>
    /// Единственное место, где считается прогресс команды по этапам задачи.
    /// </summary>
    public static class ProgressCalculator
    {
        /// <summary>Множитель для перевода доли (0..1) в проценты (0..100).</summary>
        private const double PercentMultiplier = 100.0;

        /// <summary>Прогресс задачи, у которой ещё нет ни одного этапа.</summary>
        public const double ProgressWithoutStages = 0;

        /// <summary>
        /// Возвращает процент выполненных этапов: от 0 до 100.
        /// Для задачи без этапов возвращает <see cref="ProgressWithoutStages"/>.
        /// </summary>
        public static double CalculatePercent(int completedStages, int totalStages)
        {
            if (totalStages <= 0)
                return ProgressWithoutStages;

            return (double)completedStages / totalStages * PercentMultiplier;
        }
    }
}
