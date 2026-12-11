using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Views;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ExileCompanion.Desktop.Tests.ViewModels;

public class PassiveTreeCanvasTests
{
    [Fact]
    public Task Canvas_DrawsTreeNode()
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var node = new PassiveNode("1", "Power", 0, 0, false, false, false, []);
                var canvas = new PassiveTreeCanvas { Tree = new PassiveTree([node], []) };
                canvas.Measure(new Size(100, 100));
                canvas.Arrange(new Rect(0, 0, 100, 100));
                var bitmap = new RenderTargetBitmap(100, 100, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(canvas);
                var pixel = new byte[4];
                bitmap.CopyPixels(new Int32Rect(50, 50, 1, 1), pixel, 4, 0);
                Assert.Equal(255, pixel[3]);
                completion.SetResult(true);
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("Warrior1", "Warrior1", true)]
    [InlineData(null, "Warrior1", false)]
    [InlineData("Warrior1", null, false)]
    [InlineData("Warrior1", "Warrior2", false)]
    public Task Canvas_DrawsOnlyConnectionsWithinSameTree(string? firstAscendancy, string? secondAscendancy, bool visible)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var first = new PassiveNode("1", "First", 0, 0, false, false, false, [], firstAscendancy);
                var second = new PassiveNode("2", "Second", 100, 0, false, false, false, [], secondAscendancy);
                var canvas = new PassiveTreeCanvas { Tree = new PassiveTree([first, second], [new PassiveConnection(first, second)]) };
                canvas.Measure(new Size(100, 100));
                canvas.Arrange(new Rect(0, 0, 100, 100));
                var bitmap = new RenderTargetBitmap(100, 100, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(canvas);
                var pixel = new byte[4];
                bitmap.CopyPixels(new Int32Rect(50, 50, 1, 1), pixel, 4, 0);
                Assert.Equal(visible, pixel[3] > 0);
                completion.SetResult(true);
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
