namespace NumericalIntegrationApp.Models {
  // Доступные методы численного интегрирования
  public enum IntegrationMethod {
    LeftRectangle,
    RightRectangle,
    MidpointRectangle,
    Trapezoid,
    Simpson
  }

  // Расширение: порядок точности метода (для оценки погрешности по Рунге)
  public static class IntegrationMethodExtensions {
    public static int GetOrder(this IntegrationMethod method) {
      return method switch {
        IntegrationMethod.LeftRectangle => 1,
        IntegrationMethod.RightRectangle => 1,
        IntegrationMethod.MidpointRectangle => 2,
        IntegrationMethod.Trapezoid => 2,
        IntegrationMethod.Simpson => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(method))
      };
    }

    public static string GetDisplayName(this IntegrationMethod method) {
      return method switch {
        IntegrationMethod.LeftRectangle => "Левые прямоугольники",
        IntegrationMethod.RightRectangle => "Правые прямоугольники",
        IntegrationMethod.MidpointRectangle => "Средние прямоугольники",
        IntegrationMethod.Trapezoid => "Трапеции",
        IntegrationMethod.Simpson => "Симпсон",
        _ => method.ToString()
      };
    }
  }
}