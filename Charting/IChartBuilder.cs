using System.Windows.Forms.DataVisualization.Charting;
using NumericalIntegrationApp.Models;

namespace NumericalIntegrationApp.Charting {
  public interface IChartBuilder {
    void Build(
      Chart chart,
      string expression,
      double lowerBound,
      double upperBound,
      IEnumerable<IntegrationResult> results,
      bool showHistory);
  }
}