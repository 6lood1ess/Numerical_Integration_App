using System.Windows.Forms.DataVisualization.Charting;
using NumericalIntegrationApp.Charting;
using NumericalIntegrationApp.Models;
using NumericalIntegrationApp.Presenters;
using NumericalIntegrationApp.Services;
using NumericalIntegrationApp.Theme;
using NumericalIntegrationApp.Validators;
using NumericalIntegrationApp.Views;
using GdiFont = System.Drawing.Font;

namespace NumericalIntegrationApp.Forms {
  public class MainForm : Form, IMainView {
    private Panel _sidebar;
    private Panel _workspace;

    private TextBox _txtFunction, _txtLowerBound, _txtUpperBound, _txtEpsilon;
    private CheckBox _chkLeftRectangle, _chkRightRectangle, _chkMidpointRectangle,
                     _chkTrapezoid, _chkSimpson;

    private RadioButton _radioHistoryMode;
    private ComboBox _cmbHistoryMethods;
    private Button _btnPrevStep, _btnNextStep;
    private Label _lblStepInfo;

    private Chart _chart;
    private Panel _chartContainer;

    private TextBox _txtResults;

    private Button _btnCalculate, _btnClear, _btnBuild;

    private readonly IChartBuilder _chartBuilder;
    private readonly MainPresenter _presenter;

    // Флаг, чтобы программное изменение ComboBox не вызывало лишних событий
    private bool _suppressMethodChange;

    public MainForm() {
      BuildUi();
      var evaluator = new FunctionEvaluator();
      var validator = new InputValidator();
      var solver = new IntegrationSolver(evaluator);
      _chartBuilder = new FunctionChartBuilder(evaluator);
      _presenter = new MainPresenter(this, validator, solver);
    }

    // Свойства IMainView
    public string FunctionExpression => _txtFunction.Text;
    public string LowerBoundText => _txtLowerBound.Text;
    public string UpperBoundText => _txtUpperBound.Text;
    public string EpsilonText => _txtEpsilon.Text;

    public bool IsLeftRectangleSelected => _chkLeftRectangle.Checked;
    public bool IsRightRectangleSelected => _chkRightRectangle.Checked;
    public bool IsMidpointRectangleSelected => _chkMidpointRectangle.Checked;
    public bool IsTrapezoidSelected => _chkTrapezoid.Checked;
    public bool IsSimpsonSelected => _chkSimpson.Checked;

    public bool IsHistoryModeEnabled => _radioHistoryMode.Checked;

    public IntegrationMethod? SelectedHistoryMethod {
      get {
        if (_cmbHistoryMethods.SelectedItem is MethodComboItem item) return item.Method;
        return null;
      }
    }

    // События
    public event EventHandler CalculateRequested;
    public event EventHandler ClearRequested;
    public event EventHandler BuildChartRequested;
    public event EventHandler HistoryModeChanged;
    public event EventHandler HistoryMethodChanged;
    public event EventHandler HistoryPreviousStepRequested;
    public event EventHandler HistoryNextStepRequested;

    // Методы IMainView
    public void ShowResults(IEnumerable<IntegrationResult> results) {
      var lines = new List<string>();

      foreach (var result in results) {
        lines.Add($"{result.Method.GetDisplayName()}");
        lines.Add($"-  n = {result.OptimalPartitionCount}");
        lines.Add($"-  I = {result.OptimalValue:F6}");
        lines.Add($"-  Попыток: {result.AttemptsCount}");

        string timeText;
        if (result.CpuTimeMilliseconds < 1.0) {
          timeText = (result.CpuTimeMilliseconds * 1000).ToString("F4") + " мкс";
        } else {
          timeText = result.CpuTimeMilliseconds.ToString("F4") + " мс";
        }
        lines.Add($"-  Процессорное время: {timeText}");
        lines.Add("");
      }

      _txtResults.Text = string.Join(Environment.NewLine, lines);
    }

    public void ClearResults() {
      _txtResults.Text = "Результаты появятся после расчёта";
      _lblStepInfo.Text = "";
    }

    // Заполнение ComboBox методов и доступность стрелок
    public void UpdateHistoryControls(IEnumerable<IntegrationMethod> methods, IntegrationMethod? selectedMethod) {
      _suppressMethodChange = true;
      _cmbHistoryMethods.Items.Clear();

      foreach (var method in methods) {
        var item = new MethodComboItem(method);
        _cmbHistoryMethods.Items.Add(item);

        if (selectedMethod.HasValue && method == selectedMethod.Value) {
          _cmbHistoryMethods.SelectedItem = item;
        }
      }

      if (_cmbHistoryMethods.SelectedItem == null && _cmbHistoryMethods.Items.Count > 0) {
        _cmbHistoryMethods.SelectedIndex = 0;
      }

      _suppressMethodChange = false;

      bool hasMethods = _cmbHistoryMethods.Items.Count > 0;
      _cmbHistoryMethods.Enabled = hasMethods;
      _btnPrevStep.Enabled = hasMethods;
      _btnNextStep.Enabled = hasMethods;
    }

    // Вывод данных текущего шага: красный, пока не оптимальный; зелёный в случае оптимального
    public void UpdateHistoryStepInfo(IntegrationStep step, bool isOptimal) {
      _lblStepInfo.Text = $"n = {step.PartitionCount}    I = {step.ApproximateValue:F6}";
      _lblStepInfo.ForeColor = isOptimal ? AppTheme.Success : AppTheme.Danger;
    }

    public void BuildChart(string expression, double lowerBound, double upperBound, IntegrationResult singleResult) {
      if (singleResult == null) {
        _chartBuilder.Build(_chart, expression, lowerBound, upperBound, Enumerable.Empty<IntegrationResult>(), false);
      } else {
        _chartBuilder.Build(_chart, expression, lowerBound, upperBound, new[] { singleResult }, true);
      }
    }

    public void ShowError(string message) {
      MessageBox.Show(message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public void ShowInfo(string message) {
      MessageBox.Show(message, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // Построение UI
    private void BuildUi() {
      this.Text = "Численное интегрирование";
      this.ClientSize = new Size(1240, 760);
      this.MinimumSize = new Size(1100, 680);
      this.StartPosition = FormStartPosition.CenterScreen;
      this.BackColor = AppTheme.Background;
      this.Font = AppTheme.FontRegular;

      _workspace = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.Background };
      this.Controls.Add(_workspace);

      _sidebar = new Panel { Dock = DockStyle.Left, Width = 360, BackColor = AppTheme.Sidebar };
      this.Controls.Add(_sidebar);

      BuildSidebar();
      BuildWorkspace();
    }

    private void BuildSidebar() {
      int top = 8;

      _sidebar.Controls.Add(new Label {
        Text = "Численное интегрирование",
        Font = AppTheme.FontTitle, ForeColor = Color.White,
        Location = new Point(42, top), AutoSize = true
      });

      top += 30;

      _sidebar.Controls.Add(new Label {
        Text = "Вычисление определённого интеграла",
        Font = AppTheme.FontRegular, ForeColor = AppTheme.SidebarText,
        Location = new Point(62, top), AutoSize = true
      });

      top += 48;

      _txtFunction = CreateSidebarField("Функция f(x)", ref top);
      _txtFunction.Text = "sin(x)";

      _txtLowerBound = CreateSidebarField("Нижняя граница a", ref top);
      _txtLowerBound.Text = "0";

      _txtUpperBound = CreateSidebarField("Верхняя граница b", ref top);
      _txtUpperBound.Text = "3,14";

      _txtEpsilon = CreateSidebarField("Точность ε", ref top);
      _txtEpsilon.Text = "0,0001";

      top += 12;

      _sidebar.Controls.Add(new Label {
        Text = "Методы интегрирования",
        Font = AppTheme.FontBold, ForeColor = AppTheme.SidebarText,
        Location = new Point(22, top), AutoSize = true
      });

      top += 24;

      _chkLeftRectangle = CreateSidebarCheckBox("Левые прямоугольники", ref top);
      _chkRightRectangle = CreateSidebarCheckBox("Правые прямоугольники", ref top);
      _chkMidpointRectangle = CreateSidebarCheckBox("Средние прямоугольники", ref top);
      _chkTrapezoid = CreateSidebarCheckBox("Трапеции", ref top);
      _chkSimpson = CreateSidebarCheckBox("Симпсон", ref top);
      _chkMidpointRectangle.Checked = true;
      _chkTrapezoid.Checked = true;
      _chkSimpson.Checked = true;

      top += 24;

      _btnCalculate = CreateSidebarButton("Рассчитать", AppTheme.Accent, ref top);
      _btnCalculate.Click += (s, e) => CalculateRequested?.Invoke(this, EventArgs.Empty);

      _btnBuild = CreateSidebarButton("Построить график", AppTheme.AccentHover, ref top);
      _btnBuild.Click += (s, e) => BuildChartRequested?.Invoke(this, EventArgs.Empty);

      // RadioButton для режима истории
      _radioHistoryMode = new RadioButton {
        Text = "Режим истории разбиений",
        Font = AppTheme.FontBold,
        ForeColor = AppTheme.SidebarText,
        Location = new Point(24, top),
        Width = _sidebar.Width - 48,
        Height = 40,
        Appearance = Appearance.Button,
        TextAlign = ContentAlignment.MiddleCenter,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(58, 68, 90)
      };
      _radioHistoryMode.FlatAppearance.BorderSize = 0;
      _radioHistoryMode.CheckedChanged += (s, e) => HistoryModeChanged?.Invoke(this, EventArgs.Empty);
      _sidebar.Controls.Add(_radioHistoryMode);

      top += 50;

      _btnClear = CreateSidebarButton("Очистить", Color.FromArgb(58, 68, 90), ref top);
      _btnClear.Click += (s, e) => {
        ClearRequested?.Invoke(this, EventArgs.Empty);
        _txtFunction.Clear();
        _txtLowerBound.Clear();
        _txtUpperBound.Clear();
        _txtEpsilon.Clear();
        _radioHistoryMode.Checked = false;
      };
    }

    private TextBox CreateSidebarField(string caption, ref int top) {
      _sidebar.Controls.Add(new Label {
        Text = caption, Font = AppTheme.FontBold,
        ForeColor = AppTheme.SidebarText,
        Location = new Point(22, top), AutoSize = true
      });

      top += 24;

      var textBox = new TextBox {
        Location = new Point(24, top), Width = _sidebar.Width - 48,
        Font = AppTheme.FontRegular, BorderStyle = BorderStyle.FixedSingle
      };
      _sidebar.Controls.Add(textBox);

      top += 42;

      return textBox;
    }

    private CheckBox CreateSidebarCheckBox(string caption, ref int top) {
      var checkBox = new CheckBox {
        Text = caption, Font = AppTheme.FontRegular,
        ForeColor = AppTheme.SidebarText,
        Location = new Point(24, top),
        Width = _sidebar.Width - 48, Height = 24
      };
      _sidebar.Controls.Add(checkBox);

      top += 28;

      return checkBox;
    }

    private Button CreateSidebarButton(string text, Color backColor, ref int top) {
      var button = new Button {
        Text = text, Location = new Point(24, top),
        Width = _sidebar.Width - 48, Height = 40,
        FlatStyle = FlatStyle.Flat, BackColor = backColor,
        ForeColor = Color.White, Font = AppTheme.FontBold,
        Cursor = Cursors.Hand
      };
      button.FlatAppearance.BorderSize = 0;
      _sidebar.Controls.Add(button);

      top += 50;

      return button;
    }

    private void BuildWorkspace() {
      // 1. Верхняя панель истории (ComboBox методов) (видна только в режиме истории)
      var historyPanel = new Panel {
        Dock = DockStyle.Top,
        Height = 56,
        BackColor = AppTheme.Background,
        Padding = new Padding(8, 22, 8, 10),
        Visible = false
      };

      _cmbHistoryMethods = new ComboBox {
        Dock = DockStyle.Left,
        Width = 260,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = AppTheme.FontRegular,
        Enabled = false
      };
      _cmbHistoryMethods.SelectedIndexChanged += (s, e) => {
        if (_suppressMethodChange) return;
        HistoryMethodChanged?.Invoke(this, EventArgs.Empty);
      };

      historyPanel.Controls.Add(_cmbHistoryMethods);
      historyPanel.Controls.Add(new Label {
        Text = "Метод:",
        Dock = DockStyle.Left,
        Width = 60,
        TextAlign = ContentAlignment.MiddleRight,
        Padding = new Padding(0, 0, 6, 0),
        ForeColor = AppTheme.TextPrimary
      });

      // 2. Панель данных текущего шага (под графиком)
      var stepInfoPanel = new Panel {
        Dock = DockStyle.Bottom,
        Height = 36,
        BackColor = AppTheme.Card,
        Padding = new Padding(16, 0, 16, 0)
      };

      _lblStepInfo = new Label {
        Text = "",
        Font = new GdiFont("Consolas", 11f, FontStyle.Bold),
        ForeColor = AppTheme.Danger,
        Dock = DockStyle.Top,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(0, 4, 0, 0)
      };
      stepInfoPanel.Controls.Add(_lblStepInfo);

      // 3. Контейнер для графика + стрелки по бокам
      _chartContainer = new Panel {
        Dock = DockStyle.Fill,
        BackColor = AppTheme.Card,
        Padding = new Padding(40, 8, 40, 8)
      };

      _chart = new Chart { Dock = DockStyle.Fill, BackColor = AppTheme.Card };
      _chart.ChartAreas.Add(new ChartArea("MainArea") { BackColor = AppTheme.Card });
      _chart.Legends.Add(new Legend("MainLegend") {
        Docking = Docking.Bottom, Alignment = StringAlignment.Center,
        BackColor = Color.Transparent, ForeColor = AppTheme.TextSecondary,
        Font = AppTheme.FontRegular, Position = new ElementPosition(0, 84, 100, 22)
      });

      // Кнопки-стрелки
      _btnPrevStep = new Button {
        Text = "◀",
        Size = new Size(30, 80),
        FlatStyle = FlatStyle.Flat,
        BackColor = AppTheme.Accent,
        ForeColor = Color.White,
        Font = new GdiFont("Segoe UI", 14f, FontStyle.Bold),
        Enabled = false,
        Cursor = Cursors.Hand,
        Anchor = AnchorStyles.Left
      };
      _btnPrevStep.FlatAppearance.BorderSize = 0;
      _btnPrevStep.Location = new Point(
        _chartContainer.Padding.Left - _btnPrevStep.Width - 4,
        _chartContainer.ClientSize.Height / 2 - _btnPrevStep.Height / 2);
      _btnPrevStep.Click += (s, e) => HistoryPreviousStepRequested?.Invoke(this, EventArgs.Empty);

      _btnNextStep = new Button {
        Text = "▶",
        Size = new Size(30, 80),
        FlatStyle = FlatStyle.Flat,
        BackColor = AppTheme.Accent,
        ForeColor = Color.White,
        Font = new GdiFont("Segoe UI", 14f, FontStyle.Bold),
        Enabled = false,
        Cursor = Cursors.Hand,
        Anchor = AnchorStyles.Right
      };
      _btnNextStep.FlatAppearance.BorderSize = 0;
      _btnNextStep.Location = new Point(
        _chartContainer.ClientSize.Width - _chartContainer.Padding.Right + 4,
        _chartContainer.ClientSize.Height / 2 - _btnNextStep.Height / 2);
      _btnNextStep.Click += (s, e) => HistoryNextStepRequested?.Invoke(this, EventArgs.Empty);

      _chartContainer.Controls.Add(_chart);
      _chartContainer.Controls.Add(_btnNextStep);
      _chartContainer.Controls.Add(_btnPrevStep);

      // 4. Блок результатов внизу
      var resultsPanel = new Panel {
        Dock = DockStyle.Bottom,
        Height = 200,
        BackColor = AppTheme.Card,
        Padding = new Padding(16, 8, 16, 12)
      };

      var lblResultsHeader = new Label {
        Text = "Результаты:",
        Font = AppTheme.FontHeader,
        ForeColor = AppTheme.TextPrimary,
        Dock = DockStyle.Top,
        Height = 50,
        TextAlign = ContentAlignment.MiddleLeft
      };

      _txtResults = new TextBox {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new GdiFont("Consolas", 9.5f),
        BorderStyle = BorderStyle.None,
        BackColor = AppTheme.Card,
        Text = "Результаты появятся после расчёта"
      };

      resultsPanel.Controls.Add(_txtResults);
      resultsPanel.Controls.Add(lblResultsHeader);

      // Сборка workspace
      _workspace.Controls.Add(_chartContainer);
      _workspace.Controls.Add(stepInfoPanel);
      _workspace.Controls.Add(resultsPanel);
      _workspace.Controls.Add(historyPanel);

      // Панель истории показывается только при включении режима
      this.HistoryModeChanged += (s, e) => {
        historyPanel.Visible = _radioHistoryMode.Checked;
      };
    }

    // Вспомогательный класс для ComboBox (чтобы отображать читаемое имя метода)
    private sealed class MethodComboItem {
      public IntegrationMethod Method { get; }
      public MethodComboItem(IntegrationMethod method) { Method = method; }
      public override string ToString() => Method.GetDisplayName();
    }
  }
}