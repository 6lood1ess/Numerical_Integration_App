using NumericalIntegrationApp.Infrastructure;
using NumericalIntegrationApp.Models;
using NumericalIntegrationApp.Services;
using NumericalIntegrationApp.Validators;
using NumericalIntegrationApp.Views;

namespace NumericalIntegrationApp.Presenters {
  public class MainPresenter {
    private readonly IMainView _view;
    private readonly IInputValidator _validator;
    private readonly IIntegrationSolver _solver;

    private List<IntegrationResult> _lastResults = new List<IntegrationResult>();
    private IntegrationMethod? _currentHistoryMethod;
    private int _currentHistoryStepIndex;

    public MainPresenter(IMainView view, IInputValidator validator, IIntegrationSolver solver) {
      _view = view ?? throw new ArgumentNullException(nameof(view));
      _validator = validator ?? throw new ArgumentNullException(nameof(validator));
      _solver = solver ?? throw new ArgumentNullException(nameof(solver));

      _view.CalculateRequested += OnCalculateRequested;
      _view.ClearRequested += OnClearRequested;
      _view.BuildChartRequested += OnBuildChartRequested;
      _view.HistoryModeChanged += OnHistoryModeChanged;
      _view.HistoryMethodChanged += OnHistoryMethodChanged;
      _view.HistoryPreviousStepRequested += OnHistoryPreviousStepRequested;
      _view.HistoryNextStepRequested += OnHistoryNextStepRequested;
    }

    private void OnCalculateRequested(object sender, EventArgs e) {
      var validation = _validator.Validate(
        _view.FunctionExpression,
        _view.LowerBoundText,
        _view.UpperBoundText,
        _view.EpsilonText,
        _view.IsLeftRectangleSelected
          || _view.IsRightRectangleSelected
          || _view.IsMidpointRectangleSelected
          || _view.IsTrapezoidSelected
          || _view.IsSimpsonSelected);

      if (!validation.IsValid) {
        _view.ShowError(validation.ErrorMessage);
        return;
      }

      NumberParser.TryParse(_view.LowerBoundText, out double lowerBound);
      NumberParser.TryParse(_view.UpperBoundText, out double upperBound);
      NumberParser.TryParse(_view.EpsilonText, out double epsilon);

      try {
        _lastResults = new List<IntegrationResult>();
        var function = new FunctionDefinition(_view.FunctionExpression);

        void SolveIfSelected(bool selected, IntegrationMethod method) {
          if (!selected) return;

          _lastResults.Add(_solver.Solve(new IntegrationParameters(
            function, lowerBound, upperBound, epsilon, method)));
        }

        SolveIfSelected(_view.IsLeftRectangleSelected, IntegrationMethod.LeftRectangle);
        SolveIfSelected(_view.IsRightRectangleSelected, IntegrationMethod.RightRectangle);
        SolveIfSelected(_view.IsMidpointRectangleSelected, IntegrationMethod.MidpointRectangle);
        SolveIfSelected(_view.IsTrapezoidSelected, IntegrationMethod.Trapezoid);
        SolveIfSelected(_view.IsSimpsonSelected, IntegrationMethod.Simpson);

        _currentHistoryMethod = null;
        _currentHistoryStepIndex = 0;

        _view.ShowResults(_lastResults);
        UpdateHistoryControls();

        var firstResult = _lastResults.FirstOrDefault();
        if (firstResult != null) {
          var optimalStep = firstResult.History.First(s => s.PartitionCount == firstResult.OptimalPartitionCount);
          _view.BuildChart(_view.FunctionExpression, lowerBound, upperBound, firstResult);
          _view.UpdateHistoryStepInfo(optimalStep, true);
        }

      } catch (Exception ex) { _view.ShowError(ex.Message); }
    }

    private void OnBuildChartRequested(object sender, EventArgs e) {
      var validation = _validator.Validate(
      _view.FunctionExpression, _view.LowerBoundText,
      _view.UpperBoundText, _view.EpsilonText, true);

      if (!validation.IsValid) {
        _view.ShowError(validation.ErrorMessage);
        return;
      }

      NumberParser.TryParse(_view.LowerBoundText, out double lowerBound);
      NumberParser.TryParse(_view.UpperBoundText, out double upperBound);

      try {
        _view.BuildChart(_view.FunctionExpression, lowerBound, upperBound, null);
      } catch (Exception ex) {
        _view.ShowError($"Ошибка построения графика: {ex.Message}");
      }
    }

    // История

    // При включении/выключении режима истории
    private void OnHistoryModeChanged(object sender, EventArgs e) {
      if (!_view.IsHistoryModeEnabled) {
        // Выключаем - возвращается к оптимальному разбиению первого метода
        var firstResult = _lastResults.FirstOrDefault();

        if (firstResult != null) {
          var optimalStep = firstResult.History.First(s => s.PartitionCount == firstResult.OptimalPartitionCount);

          NumberParser.TryParse(_view.LowerBoundText, out double lb);
          NumberParser.TryParse(_view.UpperBoundText, out double ub);

          _view.BuildChart(_view.FunctionExpression, lb, ub, firstResult);
          _view.UpdateHistoryStepInfo(optimalStep, true);
        }

        return;
      }

      // Включаем - показывает первый метод и его первый шаг
      if (_lastResults.Count == 0) {
        _view.ShowInfo("Сначала выполните расчёт");
        return;
      }

      _currentHistoryMethod = _lastResults.First().Method;
      _currentHistoryStepIndex = 0;
      UpdateHistoryControls();
      RefreshHistoryChart();
    }

    // При смене метода в ComboBox
    private void OnHistoryMethodChanged(object sender, EventArgs e) {
      if (_view.SelectedHistoryMethod == null) return;

      _currentHistoryMethod = _view.SelectedHistoryMethod;
      _currentHistoryStepIndex = 0;
      RefreshHistoryChart();
    }

    // Стрелка влево
    private void OnHistoryPreviousStepRequested(object sender, EventArgs e) {
      if (_currentHistoryMethod == null) return;

      var result = FindResult(_currentHistoryMethod.Value);
      if (result == null) return;

      if (_currentHistoryStepIndex > 0) {
        _currentHistoryStepIndex--;
        RefreshHistoryChart();
      }
    }

    // Стрелка вправо
    private void OnHistoryNextStepRequested(object sender, EventArgs e) {
      if (_currentHistoryMethod == null) return;

      var result = FindResult(_currentHistoryMethod.Value);
      if (result == null) return;

      if (_currentHistoryStepIndex < result.History.Count - 1) {
        _currentHistoryStepIndex++;
        RefreshHistoryChart();
      }
    }

    // Обновление ComboBox и доступности стрелок
    private void UpdateHistoryControls() {
      var methods = _lastResults.Select(r => r.Method).ToList();
      _view.UpdateHistoryControls(methods, _currentHistoryMethod);
    }

    // Перерисовка графика и панели данных для текущего шага
    private void RefreshHistoryChart() {
      if (_currentHistoryMethod == null) return;

      var result = FindResult(_currentHistoryMethod.Value);
      if (result == null || result.History.Count == 0) return;

      if (_currentHistoryStepIndex >= result.History.Count) {
        _currentHistoryStepIndex = result.History.Count - 1;
      }

      var step = result.History[_currentHistoryStepIndex];
      bool isOptimal = step.PartitionCount == result.OptimalPartitionCount
                     && Math.Abs(step.ApproximateValue - result.OptimalValue) < 1e-12;

      NumberParser.TryParse(_view.LowerBoundText, out double lb);
      NumberParser.TryParse(_view.UpperBoundText, out double ub);

      // Передача результата с одним шагом, чтобы построитель нарисовал именно его
      var singleResult = new IntegrationResult {
        Method = result.Method,
        OptimalValue = step.ApproximateValue,
        OptimalPartitionCount = step.PartitionCount,
        History = new List<IntegrationStep> { step }
      };

      _view.BuildChart(_view.FunctionExpression, lb, ub, singleResult);
      _view.UpdateHistoryStepInfo(step, isOptimal);
    }

    private IntegrationResult FindResult(IntegrationMethod method) {
      return _lastResults.FirstOrDefault(r => r.Method == method);
    }

    // Очистка
    private void OnClearRequested(object sender, EventArgs e) {
      _lastResults.Clear();
      _currentHistoryMethod = null;
      _currentHistoryStepIndex = 0;
      _view.ClearResults();
      _view.UpdateHistoryControls(Enumerable.Empty<IntegrationMethod>(), null);
    }
  }
}