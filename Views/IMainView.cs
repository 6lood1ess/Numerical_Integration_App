using NumericalIntegrationApp.Models;

namespace NumericalIntegrationApp.Views {
  public interface IMainView {
    // Входные данные
    string FunctionExpression { get; }
    string LowerBoundText { get; }
    string UpperBoundText { get; }
    string EpsilonText { get; }

    // Выбранные методы
    bool IsLeftRectangleSelected { get; }
    bool IsRightRectangleSelected { get; }
    bool IsMidpointRectangleSelected { get; }
    bool IsTrapezoidSelected { get; }
    bool IsSimpsonSelected { get; }

    // Режим истории
    bool IsHistoryModeEnabled { get; }
    IntegrationMethod? SelectedHistoryMethod { get; }

    // Методы View, вызываемые презентером
    void ShowResults(IEnumerable<IntegrationResult> results);
    void ClearResults();
    void UpdateHistoryControls(IEnumerable<IntegrationMethod> methods, IntegrationMethod? selectedMethod);
    void UpdateHistoryStepInfo(IntegrationStep step, bool isOptimal);
    void BuildChart(string expression, double lowerBound, double upperBound, IntegrationResult singleResult);
    void ShowError(string message);
    void ShowInfo(string message);

    // События
    event EventHandler CalculateRequested;
    event EventHandler ClearRequested;
    event EventHandler BuildChartRequested;
    event EventHandler HistoryModeChanged;
    event EventHandler HistoryMethodChanged;
    event EventHandler HistoryPreviousStepRequested;
    event EventHandler HistoryNextStepRequested;
  }
}