namespace NumericalIntegrationApp.Models {
  // Результат вычисления интеграла при найденном оптимальном числе разбиений
  public class IntegrationStep {
    public int PartitionCount { get; set; }
    public double ApproximateValue { get; set; }
    public double ErrorEstimate { get; set; }
  }
}