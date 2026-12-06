using NumericalIntegrationApp.Models;

namespace NumericalIntegrationApp.Services {
  // Интерфейс решателя численного интегрирования
  public interface IIntegrationSolver {
    IntegrationResult Solve(IntegrationParameters parameters);
  }
}