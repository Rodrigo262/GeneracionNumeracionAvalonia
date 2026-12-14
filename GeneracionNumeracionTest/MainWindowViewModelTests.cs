using GeneracionNumeracionAvalonia.Models;
using GeneracionNumeracionAvalonia.Services;
using GeneracionNumeracionAvalonia.ViewModels;
using Moq;
using MsBox.Avalonia.Enums;

namespace GeneradorNumeracionTest;

public class MainWindowViewModelTests
{
    Mock<IMessageBox> _messageBox = null!;
    Mock<IFileDialogService> _fileDialog = null!;
    Mock<INumberingExporter> _exporter = null!;
    Mock<IAppLifetime> _lifetime = null!;
    MainWindowViewModel _viewModel = null!;

    [SetUp]
    public void SetUp()
    {
        _messageBox = new Mock<IMessageBox>();
        _messageBox
            .Setup(m => m.ShowAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<ButtonEnum>(), It.IsAny<Icon>()))
            .ReturnsAsync(ButtonResult.Ok);
        _fileDialog = new Mock<IFileDialogService>();
        _exporter = new Mock<INumberingExporter>();
        _lifetime = new Mock<IAppLifetime>();

        _viewModel = new MainWindowViewModel(
            _messageBox.Object, Mock.Of<IAppLogger>(), _fileDialog.Object, _exporter.Object, _lifetime.Object);
    }

    [Test]
    public void Start_DefaultsToOne()
    {
        Assert.That(_viewModel.Start, Is.EqualTo(1));
    }

    static IEnumerable<TestCaseData> InvalidInputs()
    {
        yield return new TestCaseData(null, 10, 1).SetName("Inicio vacío");
        yield return new TestCaseData(1, 0, 1).SetName("Fin 0");
        yield return new TestCaseData(1, null, 1).SetName("Fin vacío");
        yield return new TestCaseData(10, 5, 1).SetName("Fin menor que inicio");
        yield return new TestCaseData(1, 10, 0).SetName("0 numeradores");
        yield return new TestCaseData(1, 10, null).SetName("Numeradores vacío");
        yield return new TestCaseData(1, 3, 5).SetName("Más numeradores que registros");
    }

    [TestCaseSource(nameof(InvalidInputs))]
    public async Task Generate_InvalidInput_ShowsOneErrorAndDoesNotAskForFile(int? start, int? end, int? counters)
    {
        _viewModel.Start = start;
        _viewModel.End = end;
        _viewModel.Counters = counters;

        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _messageBox.Verify(m => m.ShowAsync(It.IsAny<string>(), It.IsAny<string>(), ButtonEnum.Ok, Icon.Error), Times.Once);
        _fileDialog.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Generate_RemainderAndUserSaysNo_DoesNotAskForFile()
    {
        _messageBox
            .Setup(m => m.ShowAsync(It.IsAny<string>(), It.IsAny<string>(), ButtonEnum.YesNo, Icon.Warning))
            .ReturnsAsync(ButtonResult.No);
        SetValidInput(start: 1, end: 51, counters: 2);

        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _fileDialog.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Generate_ValidInput_ExportsToChosenPathAndResets()
    {
        _fileDialog.Setup(f => f.PickSavePathAsync("2 Numeradores del 1 a 100", OutputFormat.Excel)).ReturnsAsync("/tmp/out.xlsx");
        SetValidInput(start: 1, end: 100, counters: 2);

        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _exporter.Verify(e => e.ExportAsync(new NumberingRequest(1, 100, 2, true), OutputFormat.Excel, "/tmp/out.xlsx"), Times.Once);
        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.Start, Is.EqualTo(1));
            Assert.That(_viewModel.End, Is.Zero);
            Assert.That(_viewModel.Counters, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Generate_UserPicksCsvInDialog_ExportsCsv()
    {
        _fileDialog.Setup(f => f.PickSavePathAsync(It.IsAny<string>(), OutputFormat.Excel)).ReturnsAsync("/tmp/out.csv");
        SetValidInput(start: 1, end: 10, counters: 1);

        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _exporter.Verify(e => e.ExportAsync(It.IsAny<NumberingRequest>(), OutputFormat.Csv, "/tmp/out.csv"), Times.Once);
    }

    [Test]
    public async Task Generate_PathWithoutExtension_AddsSelectedExtension()
    {
        _fileDialog.Setup(f => f.PickSavePathAsync(It.IsAny<string>(), OutputFormat.Csv)).ReturnsAsync("/tmp/out");
        SetValidInput(start: 1, end: 10, counters: 1);
        _viewModel.SelectedFormat = (int)OutputFormat.Csv;

        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _exporter.Verify(e => e.ExportAsync(It.IsAny<NumberingRequest>(), OutputFormat.Csv, "/tmp/out.csv"), Times.Once);
    }

    [Test]
    public async Task Generate_CancelAfterFailedSave_DoesNotReusePreviousPath()
    {
        // Antes, si un guardado fallaba, la ruta se quedaba guardada y el siguiente intento
        // escribía en ella aunque el usuario cancelase el diálogo.
        _fileDialog.SetupSequence(f => f.PickSavePathAsync(It.IsAny<string>(), It.IsAny<OutputFormat>()))
            .ReturnsAsync("/tmp/locked.xlsx")
            .ReturnsAsync((string?)null);
        _exporter.Setup(e => e.ExportAsync(It.IsAny<NumberingRequest>(), It.IsAny<OutputFormat>(), It.IsAny<string>()))
            .ThrowsAsync(new IOException("locked"));
        SetValidInput(start: 1, end: 10, counters: 1);

        await _viewModel.GenerateCommand.ExecuteAsync(null);
        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _exporter.Verify(e => e.ExportAsync(It.IsAny<NumberingRequest>(), It.IsAny<OutputFormat>(), It.IsAny<string>()), Times.Once);
        _messageBox.Verify(m => m.ShowAsync(It.IsAny<string>(), It.Is<string>(s => s.Contains("locked")), ButtonEnum.Ok, Icon.Error), Times.Once);
    }

    [Test]
    public async Task Generate_ExcelTooLarge_ShowsErrorWithoutExporting()
    {
        _fileDialog.Setup(f => f.PickSavePathAsync(It.IsAny<string>(), It.IsAny<OutputFormat>())).ReturnsAsync("/tmp/out.xlsx");
        SetValidInput(start: 1, end: 20_000, counters: 20_000);

        await _viewModel.GenerateCommand.ExecuteAsync(null);

        _exporter.VerifyNoOtherCalls();
        _messageBox.Verify(m => m.ShowAsync(It.IsAny<string>(), It.IsAny<string>(), ButtonEnum.Ok, Icon.Error), Times.Once);
    }

    [TestCase(ButtonResult.Yes, 1)]
    [TestCase(ButtonResult.No, 0)]
    public async Task Shutdown_OnlyWhenConfirmed(ButtonResult answer, int expectedShutdowns)
    {
        _messageBox
            .Setup(m => m.ShowAsync(It.IsAny<string>(), It.IsAny<string>(), ButtonEnum.YesNo, Icon.Question))
            .ReturnsAsync(answer);

        await _viewModel.ShutdownCommand.ExecuteAsync(null);

        _lifetime.Verify(l => l.Shutdown(), Times.Exactly(expectedShutdowns));
    }

    [Test]
    public async Task ShowVersion_ShowsAssemblyVersion()
    {
        _lifetime.Setup(l => l.Version).Returns("1.2.3");

        await _viewModel.ShowVersionCommand.ExecuteAsync(null);

        _messageBox.Verify(m => m.ShowAsync(It.IsAny<string>(), "Versión: 1.2.3", ButtonEnum.Ok, Icon.Info), Times.Once);
    }

    [Test]
    public void Preview_WithoutEnd_IsEmptyAndShowsNoError()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.IsPreviewEmpty, Is.True);
            Assert.That(_viewModel.InputError, Is.Null);
            Assert.That(_viewModel.PreviewColumns, Is.Empty);
        });
    }

    [Test]
    public void Preview_ValidInput_ShowsFirstNumbersAndLastOfEachCounter()
    {
        SetValidInput(start: 1, end: 1000, counters: 4);

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.IsPreviewEmpty, Is.False);
            Assert.That(_viewModel.PreviewColumns, Has.Count.EqualTo(4));
            Assert.That(_viewModel.PreviewColumns[0].Title, Is.EqualTo("Numerador 1"));
            Assert.That(_viewModel.PreviewColumns[0].Numbers, Is.EqualTo(new[] { "0001", "0002", "⋮", "0250" }));
            Assert.That(_viewModel.PreviewColumns[3].Numbers, Is.EqualTo(new[] { "0751", "0752", "⋮", "1000" }));
            Assert.That(_viewModel.SummaryText, Is.EqualTo("4 × 250 = 1.000 números"));
            Assert.That(_viewModel.RemainderText, Is.Null);
            Assert.That(_viewModel.MoreCountersText, Is.Null);
        });
    }

    [Test]
    public void Preview_FollowsNumberFormatAndShowsShortColumnsInFull()
    {
        SetValidInput(start: 1, end: 6, counters: 2);
        _viewModel.IsZeroPadded = false;

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.PreviewColumns[0].Numbers, Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(_viewModel.PreviewColumns[1].Numbers, Is.EqualTo(new[] { "4", "5", "6" }));
        });
    }

    [Test]
    public void Preview_ManyCounters_ShowsFirstSixAndCountsTheRest()
    {
        SetValidInput(start: 1, end: 100, counters: 10);

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.PreviewColumns, Has.Count.EqualTo(MainWindowViewModel.MaxPreviewColumns));
            Assert.That(_viewModel.MoreCountersText, Is.EqualTo("y 2 más"));
        });
    }

    [TestCase(51, 2, "Sobra 1 número; no se incluirá en el archivo.")]
    public void Preview_Remainder_ShowsWarning(int end, int counters, string expected)
    {
        SetValidInput(start: 1, end: end, counters: counters);

        Assert.That(_viewModel.RemainderText, Is.EqualTo(expected));
    }

    [Test]
    public void Preview_RemainderOfSeveral_UsesPlural()
    {
        SetValidInput(start: 1, end: 11, counters: 4);

        Assert.That(_viewModel.RemainderText, Is.EqualTo("Sobran 3 números; no se incluirán en el archivo."));
    }

    [Test]
    public void Preview_InvalidInput_ShowsErrorInsteadOfPreview()
    {
        SetValidInput(start: 10, end: 5, counters: 1);

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.InputError, Is.EqualTo("El registro Fin no puede ser menor o igual que el de Inicio."));
            Assert.That(_viewModel.IsPreviewEmpty, Is.True);
            Assert.That(_viewModel.SummaryText, Is.Null);
        });
    }

    void SetValidInput(int start, int end, int counters)
    {
        _viewModel.Start = start;
        _viewModel.End = end;
        _viewModel.Counters = counters;
    }
}
