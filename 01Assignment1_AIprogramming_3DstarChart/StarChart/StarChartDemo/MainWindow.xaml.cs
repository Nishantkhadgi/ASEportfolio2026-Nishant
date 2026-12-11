using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using StarChartDemo.Models;
using StarChartDemo.Services;

namespace StarChartDemo;

public partial class MainWindow : Window
{
    private StarCollection _collection = new();
    private List<Star> _visibleStars = [];
    private List<Star> _labelCandidates = [];
    private double _yaw = 0.45;
    private double _pitch = 0.28;
    private double _zoom = 1.0;
    private double _panX;
    private double _panY;
    private Point _lastMouse;
    private Point _dragStart;
    private bool _rotating;
    private bool _panning;
    private bool _movedSinceDown;
    private Star? _selectedStar;
    private Star? _comparisonStarA;
    private Star? _comparisonStarB;
    private double _maxStarRadius = 1;
    private double _distanceLogDenominator = 1;
    private Star? _currentStar;
    private Star? _flightTarget;
    private readonly DispatcherTimer _flightTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly List<DustParticle> _dustParticles = [];
    private readonly Random _random = new();
    private DateTime _flightStartedAt;
    private double _flightFromPanX, _flightFromPanY, _flightFromZoom;
    private double _flightToPanX, _flightToPanY, _flightToZoom;
    private bool _updatingNearbyList;
    private const double FlightDurationSeconds = 2.4;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadBundledCatalogue();
        _flightTimer.Tick += FlightTimer_Tick;
    }

    private void LoadBundledCatalogue()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "bigstarchart.csv");
        try
        {
            _collection = StarCollection.LoadFromCsv(path);
            _visibleStars = _collection.Stars.OrderByDescending(star => star.DistanceLightYears).ToList();
            UpdateCameraDistance();
            UpdateLabelCandidates();
            UpdateNearbyStars();
            CountText.Text = $"{_collection.Stars.Count:N0} stars  |  {_collection.ProperlyNamedCount:N0} proper names  |  {_collection.CatalogueNamedCount:N0} catalogue names";
            RenderChart();
            if (_collection.Stars.Count < 2000)
                MessageBox.Show($"Only {_collection.Stars.Count:N0} stars loaded. The assessment asks for at least 2,000.",
                    "Star count check", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not load the bundled star catalogue.\n\n{ex.Message}",
                "Star data error", MessageBoxButton.OK, MessageBoxImage.Error);
            CountText.Text = "No star data loaded";
        }
    }

    private void LoadCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a HYG-format star CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _collection = StarCollection.LoadFromCsv(dialog.FileName);
            _selectedStar = null;
            _currentStar = null;
            UpdateCameraDistance();
            UpdateCountText();
            ApplyFiltersAndRender();
            if (_collection.Stars.Count < 2000)
                MessageBox.Show($"Loaded {_collection.Stars.Count:N0} stars. The assessment asks for at least 2,000.",
                    "Star count check", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The file could not be loaded. Check that it has the HYG CSV columns.\n\n{ex.Message}",
                "CSV load error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateCountText()
    {
        CountText.Text = $"Showing {_visibleStars.Count:N0} / {_collection.Stars.Count:N0} stars  |  {_collection.ProperlyNamedCount:N0} proper names";
    }

    private void UpdateCameraDistance()
    {
        _maxStarRadius = _collection.Stars.Count == 0 ? 1 : _collection.Stars.Max(item =>
            Math.Sqrt(item.X * item.X + item.Y * item.Y + item.Z * item.Z));
        if (_maxStarRadius <= 0) _maxStarRadius = 1;
        _distanceLogDenominator = Math.Log(1 + _maxStarRadius);
    }

    private void Filter_Changed(object sender, RoutedEventArgs e) => ApplyFiltersAndRender();

    private void ApplyFiltersAndRender()
    {
        if (!IsLoaded || _collection.Stars.Count == 0) return;
        var selectedFilter = (NameFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All stars";
        var search = SearchBox.Text.Trim();
        IEnumerable<Star> query = _collection.Stars;
        if (selectedFilter == "Proper names") query = query.Where(star => star.HasProperName);
        else if (selectedFilter == "Catalogue names") query = query.Where(star => !star.HasProperName);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(star => star.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase)
                || star.HygId.ToString(CultureInfo.InvariantCulture).Contains(search, StringComparison.OrdinalIgnoreCase));
        _visibleStars = query.OrderByDescending(star => star.DistanceLightYears).ToList();
        UpdateLabelCandidates();
        UpdateNearbyStars();
        UpdateCountText();
        RenderChart();
    }

    private void UpdateLabelCandidates() =>
        _labelCandidates = _visibleStars.OrderBy(star => star.ApparentMagnitude).Take(30).ToList();

    private void RenderChart()
    {
        if (!IsLoaded || ChartCanvas.ActualWidth < 10 || ChartCanvas.ActualHeight < 10) return;
        Renderer.Stars = _visibleStars;
        Renderer.LabelCandidates = _labelCandidates;
        Renderer.SelectedStar = _selectedStar;
        Renderer.ShowLabels = LabelsCheckBox.IsChecked == true;
        Renderer.Yaw = _yaw;
        Renderer.Pitch = _pitch;
        Renderer.Zoom = _zoom;
        Renderer.PanX = _panX;
        Renderer.PanY = _panY;
        Renderer.MaxStarRadius = _maxStarRadius;
        Renderer.DistanceLogDenominator = _distanceLogDenominator;
        Renderer.DustStreaks = _dustParticles.Select(particle => particle.Streak).ToList();
        Renderer.InvalidateVisual();
    }

    private void SelectStar(Star star)
    {
        _selectedStar = star;
        SelectedName.Text = star.DisplayName;
        SelectedInfo.Text = $"{(star.HasProperName ? "Proper name" : "Catalogue designation: " + star.CatalogueName)}\n" +
            $"Distance: {star.DistanceLightYears:N2} light years\n" +
            $"Brightness: {star.ApparentMagnitude:N2} magnitude\n" +
            $"Spectral class: {star.SpectralClass}\n" +
            $"Coordinates: X {star.X:N2}, Y {star.Y:N2}, Z {star.Z:N2} light years";
        RenderChart();
    }

    private void UpdateNearbyStars()
    {
        var originX = _currentStar?.X ?? 0;
        var originY = _currentStar?.Y ?? 0;
        var originZ = _currentStar?.Z ?? 0;
        var entries = _visibleStars
            .Where(star => _currentStar is null || star.HygId != _currentStar.HygId)
            .Select(star =>
            {
                var dx = star.X - originX;
                var dy = star.Y - originY;
                var dz = star.Z - originZ;
                var distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                var bearing = (Math.Atan2(dy, dx) * 180 / Math.PI + 360) % 360;
                var path = distance > 0 ? Math.Asin(Math.Clamp(dz / distance, -1, 1)) * 180 / Math.PI : 0;
                return (star, distance, bearing, path);
            })
            .Where(item => item.distance > 0)
            .OrderBy(item => item.distance)
            .Take(8)
            .Select(item => new NearbyStarEntry(item.star, item.distance, item.bearing, item.path))
            .ToList();

        _updatingNearbyList = true;
        NearbyStarsList.ItemsSource = entries;
        NearbyStarsList.SelectedItem = null;
        _updatingNearbyList = false;
    }

    private void SaveComparisonA_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedStar is null)
        {
            ComparisonSummaryText.Text = "Click a star on the chart first, then choose Set as A.";
            return;
        }

        _comparisonStarA = _selectedStar;
        UpdateComparisonSummary();
    }

    private void SaveComparisonB_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedStar is null)
        {
            ComparisonSummaryText.Text = "Click a star on the chart first, then choose Set as B.";
            return;
        }

        _comparisonStarB = _selectedStar;
        UpdateComparisonSummary();
    }

    private void ClearComparison_Click(object sender, RoutedEventArgs e)
    {
        _comparisonStarA = null;
        _comparisonStarB = null;
        UpdateComparisonSummary();
    }

    private void UpdateComparisonSummary()
    {
        if (_comparisonStarA is null || _comparisonStarB is null)
        {
            var nameA = _comparisonStarA?.DisplayName ?? "not set";
            var nameB = _comparisonStarB?.DisplayName ?? "not set";

            ComparisonSummaryText.Text =
                $"A: {nameA}\nB: {nameB}\nSelect stars and use Set as A or Set as B.";
            return;
        }

        var starA = _comparisonStarA;
        var starB = _comparisonStarB;

        var distanceDifference = Math.Abs(starA.DistanceLightYears - starB.DistanceLightYears);
        var closerMessage = distanceDifference < 0.01
            ? "The stars are about the same distance away."
            : starA.DistanceLightYears < starB.DistanceLightYears
                ? $"{starA.DisplayName} is closer by {distanceDifference:N2} light years."
                : $"{starB.DisplayName} is closer by {distanceDifference:N2} light years.";

        var brightnessMessage = Math.Abs(starA.ApparentMagnitude - starB.ApparentMagnitude) < 0.01
            ? "They have about the same apparent brightness."
            : starA.ApparentMagnitude < starB.ApparentMagnitude
                ? $"{starA.DisplayName} appears brighter."
                : $"{starB.DisplayName} appears brighter.";

        ComparisonSummaryText.Text =
            $"A: {starA.DisplayName} ({starA.SpectralClass})\n" +
            $"Distance: {starA.DistanceLightYears:N2} ly | Magnitude: {starA.ApparentMagnitude:N2}\n\n" +
            $"B: {starB.DisplayName} ({starB.SpectralClass})\n" +
            $"Distance: {starB.DistanceLightYears:N2} ly | Magnitude: {starB.ApparentMagnitude:N2}\n\n" +
            $"{closerMessage}\n{brightnessMessage}";
    }

    private void NearbyStarsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingNearbyList || NearbyStarsList.SelectedItem is not NearbyStarEntry entry) return;
        StartFlight(entry.Star);
    }

    private void FlyToSelectedStar_Click(object sender, RoutedEventArgs e)
    {
        if (NearbyStarsList.SelectedItem is NearbyStarEntry entry)
            StartFlight(entry.Star);
        else if (_selectedStar is not null)
            StartFlight(_selectedStar);
        else
            FlightStatusText.Text = "Select a star from the nearby list first.";
    }

    private void ReturnToSol_Click(object sender, RoutedEventArgs e) => StartFlight(null);

    private void StartFlight(Star? target)
    {
        if (target is null && _currentStar is null && !_flightTimer.IsEnabled)
        {
            FlightStatusText.Text = "You are already at Sol, the starting point.";
            return;
        }

        _flightTimer.Stop();
        _flightTarget = target;
        _flightFromPanX = _panX;
        _flightFromPanY = _panY;
        _flightFromZoom = _zoom;
        _flightToZoom = target is null ? 1 : Math.Clamp(Math.Max(_zoom, 1.8), 0.25, 8);

        if (target is null)
        {
            _flightToPanX = 0;
            _flightToPanY = 0;
        }
        else
        {
            var projected = Renderer.ProjectStar(target, _flightToZoom, 0, 0);
            if (!projected.HasValue)
            {
                FlightStatusText.Text = "This star cannot be projected in the current chart.";
                return;
            }
            _flightToPanX = ChartCanvas.ActualWidth / 2 - projected.Value.point.X;
            _flightToPanY = ChartCanvas.ActualHeight / 2 - projected.Value.point.Y;
        }

        _flightStartedAt = DateTime.Now;
        CreateDustParticles();
        FlightStatusText.Text = target is null
            ? "Flying back to Sol…"
            : $"Flying to {target.DisplayName}…";
        _flightTimer.Start();
    }

    private void CreateDustParticles()
    {
        _dustParticles.Clear();
        var centerX = ChartCanvas.ActualWidth / 2;
        var centerY = ChartCanvas.ActualHeight / 2;
        for (var i = 0; i < 42; i++)
        {
            var angle = _random.NextDouble() * Math.PI * 2;
            var radius = _random.NextDouble() * Math.Min(ChartCanvas.ActualWidth, ChartCanvas.ActualHeight) * 0.5;
            var x = centerX + Math.Cos(angle) * radius;
            var y = centerY + Math.Sin(angle) * radius;
            _dustParticles.Add(new DustParticle(x, y, Math.Cos(angle), Math.Sin(angle)));
        }
    }

    private void FlightTimer_Tick(object? sender, EventArgs e)
    {
        var progress = Math.Clamp((DateTime.Now - _flightStartedAt).TotalSeconds / FlightDurationSeconds, 0, 1);
        var eased = progress * progress * (3 - 2 * progress);
        _panX = Lerp(_flightFromPanX, _flightToPanX, eased);
        _panY = Lerp(_flightFromPanY, _flightToPanY, eased);
        _zoom = Lerp(_flightFromZoom, _flightToZoom, eased);

        foreach (var particle in _dustParticles)
            particle.Advance(ChartCanvas.ActualWidth, ChartCanvas.ActualHeight, 2 + eased * 7);
        RenderChart();

        if (progress < 1) return;

        _flightTimer.Stop();
        _dustParticles.Clear();
        _currentStar = _flightTarget;
        if (_currentStar is null)
        {
            _selectedStar = null;
            CurrentStarText.Text = "Current location: Sol (origin)";
            SelectedName.Text = "Back at Sol";
            SelectedInfo.Text = "Starting point of the star chart.";
            FlightStatusText.Text = "Choose a nearby star to fly somewhere new.";
        }
        else
        {
            CurrentStarText.Text = $"Current location: {_currentStar.DisplayName}";
            SelectStar(_currentStar);
            FlightStatusText.Text = $"Arrived at {_currentStar.DisplayName}. Nearby stars updated.";
        }
        _flightTarget = null;
        UpdateNearbyStars();
        RenderChart();
    }

    private static double Lerp(double from, double to, double amount) => from + (to - from) * amount;

    private void CancelFlight()
    {
        if (!_flightTimer.IsEnabled) return;
        _flightTimer.Stop();
        _flightTarget = null;
        _dustParticles.Clear();
        FlightStatusText.Text = "Flight stopped at the current chart position.";
        RenderChart();
    }

    private sealed class DustParticle(double x, double y, double directionX, double directionY)
    {
        private double _x = x;
        private double _y = y;
        private readonly double _directionX = directionX;
        private readonly double _directionY = directionY;
        public (Point start, Point end) Streak =>
            (new Point(_x - _directionX * 4, _y - _directionY * 4), new Point(_x, _y));

        public void Advance(double width, double height, double speed)
        {
            _x += _directionX * speed;
            _y += _directionY * speed;
            if (_x < 0 || _x > width || _y < 0 || _y > height)
            {
                _x = width / 2;
                _y = height / 2;
            }
        }
    }

    private void ChartCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        CancelFlight();
        _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.12 : 1 / 1.12), 0.25, 8);
        RenderChart();
    }

    private void ChartCanvas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        CancelFlight();
        _rotating = true;
        _lastMouse = _dragStart = e.GetPosition(ChartCanvas);
        _movedSinceDown = false;
        ChartCanvas.CaptureMouse();
    }

    private void ChartCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_rotating) return;
        var current = e.GetPosition(ChartCanvas);
        if ((current - _dragStart).Length > 3) _movedSinceDown = true;
        _yaw += (current.X - _lastMouse.X) * 0.008;
        _pitch = Math.Clamp(_pitch + (current.Y - _lastMouse.Y) * 0.008, -1.45, 1.45);
        _lastMouse = current;
        RenderChart();
    }

    private void ChartCanvas_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var current = e.GetPosition(ChartCanvas);
        var wasClick = !_movedSinceDown;
        _rotating = false;
        if (!_panning) ChartCanvas.ReleaseMouseCapture();
        if (wasClick)
        {
            var nearest = _visibleStars
                .Select(star => (star, projection: Renderer.ProjectStar(star)))
                .Where(item => item.projection.HasValue)
                .Select(item => (item.star, distance: (item.projection!.Value.point - current).Length))
                .Where(item => item.distance <= 12)
                .OrderBy(item => item.distance)
                .FirstOrDefault();
            if (nearest.star is not null) SelectStar(nearest.star);
        }
    }

    private void ChartCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        CancelFlight();
        _panning = true; _lastMouse = e.GetPosition(ChartCanvas); ChartCanvas.CaptureMouse(); e.Handled = true;
    }

    private void ChartCanvas_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        _panning = false;
        if (!_rotating) ChartCanvas.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void ChartCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_panning) return;
        var current = e.GetPosition(ChartCanvas);
        _panX += current.X - _lastMouse.X;
        _panY += current.Y - _lastMouse.Y;
        _lastMouse = current;
        RenderChart();
    }

    private void ChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RenderChart();

    private void ResetView_Click(object sender, RoutedEventArgs e)
    {
        CancelFlight();
        _yaw = 0.45; _pitch = 0.28; _zoom = 1; _panX = 0; _panY = 0;
        RenderChart();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        CancelFlight();
        const double turn = 0.08;
        switch (e.Key)
        {
            case Key.Left: _yaw -= turn; break;
            case Key.Right: _yaw += turn; break;
            case Key.Up: _pitch = Math.Clamp(_pitch - turn, -1.45, 1.45); break;
            case Key.Down: _pitch = Math.Clamp(_pitch + turn, -1.45, 1.45); break;
            case Key.Add: case Key.OemPlus: _zoom = Math.Min(8, _zoom * 1.12); break;
            case Key.Subtract: case Key.OemMinus: _zoom = Math.Max(0.25, _zoom / 1.12); break;
            default: return;
        }
        RenderChart(); e.Handled = true;
    }
}
