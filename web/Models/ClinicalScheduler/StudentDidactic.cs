namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A student's choice of didactic (table StudentDidactic).
    /// Mapped only to tell whether a didactic has been chosen.
    /// </summary>
    public class StudentDidactic
    {
        public int Id { get; set; }
        public int? DidacticId { get; set; }
    }
}
