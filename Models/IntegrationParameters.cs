namespace NumericalIntegrationApp.Models {
  // Параметры задачи численного интегрирования
  public class IntegrationParameters {
    public FunctionDefinition Function { get; } // функция f(x)
    public double LowerBound { get; }           // левая граница a
    public double UpperBound { get; }           // правая раница b
    public double Epsilon { get; }              // точность e
    public IntegrationMethod Method { get; }    // выбранный метод

    public IntegrationParameters(FunctionDefinition function, double lowerBound, double upperBound, double epsilon, IntegrationMethod method) {
      Function = function;
      LowerBound = lowerBound;
      UpperBound = upperBound;
      Epsilon = epsilon;
      Method = method;
    }
  }
}