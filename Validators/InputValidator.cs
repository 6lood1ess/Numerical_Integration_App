using NumericalIntegrationApp.Infrastructure;

namespace NumericalIntegrationApp.Validators {
  public class InputValidator : IInputValidator {
    public ValidationResult Validate(
      string functionExpression,
      string lowerBoundText,
      string upperBoundText,
      string epsilonText,
      bool isAnyMethodSelected) {

      // 1. Проверка, что формула задана и парсится
      if (string.IsNullOrWhiteSpace(functionExpression)) {
        return ValidationResult.Fail("Введите функцию f(x)");
      }

      try {
        var parser = new ExpressionParser(functionExpression);
        parser.Evaluate(1.0); // Пробное вычисление

      } catch (Exception ex) {
        return ValidationResult.Fail($"Некорректная формула: {ex.Message}");
      }

      // 2. Проверка числовых полей
      if (!NumberParser.TryParse(lowerBoundText, out double lowerBound)) {
        return ValidationResult.Fail("Некорректное значение нижней границы (a)");
      }

      if (!NumberParser.TryParse(upperBoundText, out double upperBound)) {
        return ValidationResult.Fail("Некорректное значение верхней границы (b)");
      }

      if (!NumberParser.TryParse(epsilonText, out double epsilon)) {
        return ValidationResult.Fail("Некорректное значение точности (e)");
      }

      // 3. Смысловые проверки
      if (lowerBound >= upperBound) {
        return ValidationResult.Fail("Значение a должно быть меньше b");
      }

      if (epsilon <= 0) {
        return ValidationResult.Fail("Точность e должна быть положительной");
      }

      if (!isAnyMethodSelected) {
        return ValidationResult.Fail("Выберите хотя бы один метод интегрирования");
      }

      return ValidationResult.Ok();
    }
  }
}