namespace NumericalIntegrationApp.Models {
  // Итог работы метода: история подбора и найденное оптимальное значение
  public class IntegrationResult {
    public IntegrationMethod Method { get; set; }
    public double OptimalValue { get; set; }
    public int OptimalPartitionCount { get; set; }
    public int AttemptsCount { get; set; }
    public double CpuTimeMilliseconds { get; set; }
    public List<IntegrationStep> History { get; set; } = new List<IntegrationStep>();
  }
}