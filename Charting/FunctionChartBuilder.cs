using System.Windows.Forms.DataVisualization.Charting;
using NumericalIntegrationApp.Models;
using NumericalIntegrationApp.Services;
using NumericalIntegrationApp.Theme;

namespace NumericalIntegrationApp.Charting {
  public class FunctionChartBuilder : IChartBuilder {
    private const int PointCount = 600;

    private readonly IFunctionEvaluator _evaluator;

    public FunctionChartBuilder(IFunctionEvaluator evaluator) {
      _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
    }

    public void Build(
      Chart chart,
      string expression,
      double lowerBound,
      double upperBound,
      IEnumerable<IntegrationResult> results,
      bool showHistory) {

      if (chart == null) throw new ArgumentNullException(nameof(chart));
      if (lowerBound >= upperBound) throw new ArgumentException("a должно быть меньше b");

      chart.Series.Clear();
      chart.Titles.Clear();

      if (chart.ChartAreas.Count == 0) {
        chart.ChartAreas.Add(new ChartArea("MainArea"));
      }

      var area = chart.ChartAreas[0];
      ConfigureArea(area, lowerBound, upperBound);

      // 1. Построение кривой функции
      var points = SampleFunction(expression, lowerBound, upperBound, out double yMin, out double yMax);
      if (points.Count == 0) return;

      ApplyYAxisRange(area, yMin, yMax);
      AddFunctionSeries(chart, points);

      // 2. Отрисовка разбиения для каждого метода (если включён режим истории или оптимальные)
      if (results != null) {
        foreach (var result in results) {
          var stepToDraw = showHistory
            ? result.History.LastOrDefault()
            : result.History.FirstOrDefault(s => s.PartitionCount == result.OptimalPartitionCount);

          if (stepToDraw == null) continue;

          AddPartitionSeries(chart, expression, lowerBound, upperBound,
            stepToDraw.PartitionCount, result.Method);
        }
      }
    }

    // Настройка осей и внешнего вида области графика
    private void ConfigureArea(ChartArea area, double lowerBound, double upperBound) {
      area.BackColor = AppTheme.Card;
      area.AxisX.Title = "x";
      area.AxisY.Title = "f(x)";
      area.AxisX.LineColor = AppTheme.Border;
      area.AxisY.LineColor = AppTheme.Border;
      area.AxisX.LabelStyle.ForeColor = AppTheme.TextSecondary;
      area.AxisY.LabelStyle.ForeColor = AppTheme.TextSecondary;
      area.AxisX.LabelStyle.Font = new Font("Segoe UI", 8f);
      area.AxisY.LabelStyle.Font = new Font("Segoe UI", 8f);
      area.AxisX.TitleForeColor = AppTheme.TextSecondary;
      area.AxisY.TitleForeColor = AppTheme.TextSecondary;
      area.AxisX.TitleFont = new Font("Segoe UI", 9f, FontStyle.Bold);
      area.AxisY.TitleFont = new Font("Segoe UI", 9f, FontStyle.Bold);
      area.AxisX.MajorGrid.LineColor = AppTheme.Border;
      area.AxisY.MajorGrid.LineColor = AppTheme.Border;
      area.AxisX.MajorGrid.LineDashStyle = ChartDashStyle.Dot;
      area.AxisY.MajorGrid.LineDashStyle = ChartDashStyle.Dot;
      area.AxisX.IntervalAutoMode = IntervalAutoMode.VariableCount;
      area.AxisY.IntervalAutoMode = IntervalAutoMode.VariableCount;
      area.AxisX.Minimum = lowerBound;
      area.AxisX.Maximum = upperBound;
      area.Position.Auto = false;
      area.Position = new ElementPosition(6, 4, 92, 92);
      area.InnerPlotPosition.Auto = false;
      area.InnerPlotPosition = new ElementPosition(14, 8, 84, 76);
    }

    // Сэмплирование функции для построения кривой
    private List<PointF> SampleFunction(
      string expression, double lowerBound, double upperBound,
      out double yMin, out double yMax) {

      double step = (upperBound - lowerBound) / PointCount;
      var points = new List<PointF>(PointCount + 1);
      yMin = double.PositiveInfinity;
      yMax = double.NegativeInfinity;

      for (int index = 0; index <= PointCount; ++index) {
        double x = lowerBound + index * step;
        try {
          double y = _evaluator.Evaluate(expression, x);
          if (double.IsNaN(y) || double.IsInfinity(y)) continue;

          points.Add(new PointF((float)x, (float)y));
          if (y < yMin) yMin = y;
          if (y > yMax) yMax = y;

        } catch {
          // Пропуск точек, где функция не определена
        }
      }
      return points;
    }

    // Подгонка диапазона оси Y с отступом
    private void ApplyYAxisRange(ChartArea area, double yMin, double yMax) {
      double span = yMax - yMin;
      if (span < 1e-9) span = 1.0;
      double padding = span * 0.15;
      area.AxisY.Minimum = yMin - padding;
      area.AxisY.Maximum = yMax + padding;
    }

    // Серия с кривой функции
    private void AddFunctionSeries(Chart chart, List<PointF> points) {
      var series = new Series("Function") {
        ChartType = SeriesChartType.Line,
        BorderWidth = 2,
        Color = AppTheme.Accent,
        ChartArea = "MainArea",
        LegendText = "f(x)"
      };

      foreach (var point in points) series.Points.AddXY(point.X, point.Y);
      chart.Series.Add(series);
    }

    // Серия, визуализирующая разбиение (прямоугольники/трапеции/параболы)
    private void AddPartitionSeries(
      Chart chart, string expression,
      double lowerBound, double upperBound, int partitionCount,
      IntegrationMethod method) {

      var series = new Series($"Partitions_{method}") {
        ChartType = SeriesChartType.Line,
        BorderWidth = 1,
        Color = GetMethodColor(method),
        ChartArea = "MainArea",
        LegendText = $"{method.GetDisplayName()} (n={partitionCount})"
      };

      double stepSize = (upperBound - lowerBound) / partitionCount;

      for (int index = 0; index < partitionCount; ++index) {
        double left = lowerBound + index * stepSize;
        double right = left + stepSize;

        switch (method) {
          case IntegrationMethod.LeftRectangle: {
            // Высота прямоугольника, значение в левом конце отрезка
            double yLeft = _evaluator.Evaluate(expression, left);
            AddRectanglePoints(series, left, right, yLeft);
            break;
          }
          case IntegrationMethod.RightRectangle: {
            // Высота прямоугольника, значение в правом конце отрезка
            double yRight = _evaluator.Evaluate(expression, right);
            AddRectanglePoints(series, left, right, yRight);
            break;
          }
          case IntegrationMethod.MidpointRectangle: {
            // Высота прямоугольника, значение в середине отрезка
            double midpoint = (left + right) / 2;
            double yMid = _evaluator.Evaluate(expression, midpoint);
            AddRectanglePoints(series, left, right, yMid);
            break;
          }
          case IntegrationMethod.Trapezoid: {
            double yLeft = _evaluator.Evaluate(expression, left);
            double yRight = _evaluator.Evaluate(expression, right);
            AddTrapezoidPoints(series, left, right, yLeft, yRight);
            break;
          }
          case IntegrationMethod.Simpson: {
            // Парабола через 3 точки
            if (index % 2 != 0) break;
            double middle = left + stepSize;
            double right2 = left + 2 * stepSize;
            AddParabolaPoints(series, expression, left, middle, right2);
            break;
          }
        }
      }

      chart.Series.Add(series);
    }

    // Точки контура прямоугольника с разрывом после фигуры
    private void AddRectanglePoints(Series series, double left, double right, double height) {
      series.Points.AddXY(left, 0);
      series.Points.AddXY(left, height);
      series.Points.AddXY(right, height);
      series.Points.AddXY(right, 0);
      // Разрыв, чтобы соседние прямоугольники не соединялись линией
      series.Points.Add(new DataPoint(left, double.NaN));
    }

    // Точки контура трапеции с разрывом после фигуры
    private void AddTrapezoidPoints(Series series, double left, double right,
                                    double yLeft, double yRight) {
      series.Points.AddXY(left, 0);
      series.Points.AddXY(left, yLeft);
      series.Points.AddXY(right, yRight);
      series.Points.AddXY(right, 0);
      series.Points.Add(new DataPoint(left, double.NaN));
    }

    // Парабола Симпсона через 3 точки, с разрывом после фигуры
    private void AddParabolaPoints(Series series, string expression,
                                   double left, double middle, double right) {
      double y0 = _evaluator.Evaluate(expression, left);
      double y1 = _evaluator.Evaluate(expression, middle);
      double y2 = _evaluator.Evaluate(expression, right);

      series.Points.AddXY(left, 0);
      const int samplesPerParabola = 24;
      for (int sample = 0; sample <= samplesPerParabola; ++sample) {
        double t = (double)sample / samplesPerParabola;
        double x = left + (right - left) * t;
        double y = y0 * (2 * t - 1) * (t - 1)
                 + y1 * 4 * t * (1 - t)
                 + y2 * t * (2 * t - 1);
        series.Points.AddXY(x, y);
      }

      series.Points.AddXY(right, 0);
      series.Points.Add(new DataPoint(left, double.NaN));
    }

    // Цвет для каждого метода
    private Color GetMethodColor(IntegrationMethod method) {
      return method switch {
        IntegrationMethod.LeftRectangle => Color.RoyalBlue,
        IntegrationMethod.RightRectangle => Color.DarkOrange,
        IntegrationMethod.MidpointRectangle => Color.ForestGreen,
        IntegrationMethod.Trapezoid => Color.MediumVioletRed,
        IntegrationMethod.Simpson => Color.DarkViolet,
        _ => AppTheme.Accent
      };
    }
  }
}