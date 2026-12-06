using System.Runtime.InteropServices;
using NumericalIntegrationApp.Models;

namespace NumericalIntegrationApp.Services {
  public class IntegrationSolver : IIntegrationSolver {
    private const int MaxPartitionCount = 1_048_576;

    private readonly IFunctionEvaluator _evaluator;

    public IntegrationSolver(IFunctionEvaluator evaluator) {
      _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
    }

    public IntegrationResult Solve(IntegrationParameters parameters) {
      if (parameters == null) throw new ArgumentNullException(nameof(parameters));
      if (parameters.LowerBound >= parameters.UpperBound)
        throw new ArgumentException("Нижняя граница должна быть меньше верхней");
      if (parameters.Epsilon <= 0)
        throw new ArgumentException("Точность должна быть положительной");

      string expression = parameters.Function.Expression;
      double lowerBound = parameters.LowerBound;
      double upperBound = parameters.UpperBound;
      double epsilon = parameters.Epsilon;
      IntegrationMethod method = parameters.Method;

      // Засекаем такты процессора перед началом работы алгоритма
      ulong startCycles = GetCurrentThreadCycles();

      var result = new IntegrationResult { Method = method };
      int partitionCount = method == IntegrationMethod.Simpson ? 2 : 1;
      double previousValue = ComputeMethodValue(method, expression, lowerBound, upperBound, partitionCount);

      result.History.Add(new IntegrationStep {
        PartitionCount = partitionCount,
        ApproximateValue = previousValue,
        ErrorEstimate = double.NaN
      });

      int order = method.GetOrder();
      double denominator = Math.Pow(2, order) - 1;
      bool isOptimalFound = false;

      while (partitionCount <= MaxPartitionCount) {
        int nextPartitionCount = partitionCount * 2;
        if (method == IntegrationMethod.Simpson && nextPartitionCount % 2 != 0) {
          nextPartitionCount++;
        }

        double currentValue = ComputeMethodValue(method, expression, lowerBound, upperBound, nextPartitionCount);
        double errorEstimate = Math.Abs(currentValue - previousValue) / denominator;

        result.History.Add(new IntegrationStep {
          PartitionCount = nextPartitionCount,
          ApproximateValue = currentValue,
          ErrorEstimate = errorEstimate
        });

        if (errorEstimate <= epsilon) {
          result.OptimalValue = currentValue;
          result.OptimalPartitionCount = nextPartitionCount;
          isOptimalFound = true;

          break;
        }

        previousValue = currentValue;
        partitionCount = nextPartitionCount;
      }

      // Замер циклов процессора после расчёта
      ulong endCycles = GetCurrentThreadCycles();

      if (!isOptimalFound)
        throw new InvalidOperationException(
          "Не удалось достичь заданной точности. Увеличьте ε или измените интервал");

      // Перевод тактов в миллисекунды
      double frequency = GetPerformanceFrequency();
      if (frequency > 0 && endCycles > startCycles) {
        ulong elapsedCycles = endCycles - startCycles;
        result.CpuTimeMilliseconds = (elapsedCycles / frequency) * 1000.0;
      } else {
        result.CpuTimeMilliseconds = 0;
      }

      result.AttemptsCount = result.History.Count;
      return result;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryThreadCycleTime(IntPtr threadHandle, out ulong cycleTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryPerformanceFrequency(out long frequency);

    // Обёртка для получения текущих тактов
    private static ulong GetCurrentThreadCycles() {
      if (QueryThreadCycleTime(GetCurrentThread(), out ulong cycles)) {
        return cycles;
      }

      return 0;
    }

    private static long _cachedFrequency = 0;
    
    private static double GetPerformanceFrequency() {
      if (_cachedFrequency == 0) {
        if (QueryPerformanceFrequency(out long freq)) {
          _cachedFrequency = freq;
        }
      }

      return (double)_cachedFrequency;
    }

    // Формулы методов
    private double ComputeMethodValue(
      IntegrationMethod method, string expression,
      double lowerBound, double upperBound, int partitionCount) {

      return method switch {
        IntegrationMethod.LeftRectangle => ComputeLeftRectangle(expression, lowerBound, upperBound, partitionCount),
        IntegrationMethod.RightRectangle => ComputeRightRectangle(expression, lowerBound, upperBound, partitionCount),
        IntegrationMethod.MidpointRectangle => ComputeMidpointRectangle(expression, lowerBound, upperBound, partitionCount),
        IntegrationMethod.Trapezoid => ComputeTrapezoid(expression, lowerBound, upperBound, partitionCount),
        IntegrationMethod.Simpson => ComputeSimpson(expression, lowerBound, upperBound, partitionCount),
        _ => throw new ArgumentOutOfRangeException(nameof(method))
      };
    }

    private double ComputeLeftRectangle(string expression, double lowerBound, double upperBound, int partitionCount) {
      double stepSize = (upperBound - lowerBound) / partitionCount;
      double sum = 0;

      for (int index = 0; index < partitionCount; ++index) {
        sum += _evaluator.Evaluate(expression, lowerBound + index * stepSize);
      }

      return sum * stepSize;
    }

    private double ComputeRightRectangle(string expression, double lowerBound, double upperBound, int partitionCount) {
      double stepSize = (upperBound - lowerBound) / partitionCount;
      double sum = 0;

      for (int index = 1; index <= partitionCount; ++index) {
        sum += _evaluator.Evaluate(expression, lowerBound + index * stepSize);
      }

      return sum * stepSize;
    }

    private double ComputeMidpointRectangle(string expression, double lowerBound, double upperBound, int partitionCount) {
      double stepSize = (upperBound - lowerBound) / partitionCount;
      double sum = 0;

      for (int index = 0; index < partitionCount; ++index) {
        sum += _evaluator.Evaluate(expression, lowerBound + (index + 0.5) * stepSize);
      }

      return sum * stepSize;
    }

    private double ComputeTrapezoid(string expression, double lowerBound, double upperBound, int partitionCount) {
      double stepSize = (upperBound - lowerBound) / partitionCount;
      double sum = (_evaluator.Evaluate(expression, lowerBound)
                  + _evaluator.Evaluate(expression, upperBound)) / 2.0;

      for (int index = 1; index < partitionCount; ++index) {
        sum += _evaluator.Evaluate(expression, lowerBound + index * stepSize);
      }

      return sum * stepSize;
    }

    private double ComputeSimpson(string expression, double lowerBound, double upperBound, int partitionCount) {
      if (partitionCount % 2 != 0)
        throw new ArgumentException("Для метода Симпсона число разбиений должно быть чётным");

      double stepSize = (upperBound - lowerBound) / partitionCount;
      double sum = _evaluator.Evaluate(expression, lowerBound)
                 + _evaluator.Evaluate(expression, upperBound);

      for (int index = 1; index < partitionCount; ++index) {
        double x = lowerBound + index * stepSize;
        sum += (index % 2 == 0 ? 2.0 : 4.0) * _evaluator.Evaluate(expression, x);
      }

      return sum * stepSize / 3.0;
    }
  }
}