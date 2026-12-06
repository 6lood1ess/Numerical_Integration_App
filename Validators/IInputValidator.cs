using System.ComponentModel.DataAnnotations;

namespace NumericalIntegrationApp.Validators {
  // Проверка входных данных пользователя
  public interface IInputValidator {
    ValidationResult Validate(
      string functionExpression,
      string lowerBoundText,
      string upperBoundText,
      string epsilonText,
      bool isAnyMethodSelected);
  }
}