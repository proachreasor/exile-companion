using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.ViewModels;
using ExileCompanion.Desktop.Views;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ExileCompanion.Desktop.Tests.ViewModels;

public class CharacterDetailViewTests
{
    [Fact]
    public Task SampleDetails_AreLabeledAndDisplayed() => OnSta(() =>
    {
        var item = new CharacterItem("Storm", "Wand", "Weapon", "Rare", ["+10 Mana"], null);
        var support = new CharacterItem("", "Arcane Tempo", null, null, null, null);
        var skill = new CharacterItem("", "Spark", null, null, null, [support]);
        var details = new CharacterDetails(true, 123, [item], [skill], [42]);
        var texts = Render(details);
        Assert.Contains("Sample data - not a live character", texts);
        Assert.Contains("Storm (Wand)", texts);
        Assert.Contains("+10 Mana", texts);
        Assert.Contains("Spark", texts);
        Assert.Contains("Arcane Tempo", texts);
    });

    [Fact]
    public Task MissingDetails_AreNotPresentedAsSample() => OnSta(() =>
    {
        var texts = Render(null);
        Assert.Contains("Additional character details are unavailable from this source.", texts);
        Assert.DoesNotContain("Sample data - not a live character", texts);
    });

    [Fact]
    public Task EmptyAndUnavailableFields_AreDistinguished() => OnSta(() =>
    {
        var texts = Render(new CharacterDetails(true, null, [], null, null));
        Assert.Contains("Experience unavailable", texts);
        Assert.Contains("No equipment provided.", texts);
        Assert.Contains("Skills unavailable.", texts);
        Assert.Contains("Passive allocations unavailable.", texts);
    });

    private static List<string> Render(CharacterDetails? details)
    {
        var vm = new CharacterDetailViewModel(new FavoritesService());
        vm.LoadCharacter(new Character("id", "Name", GameId.Poe2, "Warrior", 1, "Standard", details));
        var view = new CharacterDetailView { DataContext = vm, Width = 600, Height = 1200 };
        view.Measure(new Size(600, 1200));
        view.Arrange(new Rect(0, 0, 600, 1200));
        view.UpdateLayout();
        var texts = new List<string>();
        Collect(view, texts);
        return texts;
    }

    private static void Collect(DependencyObject element, List<string> texts)
    {
        if (element is UIElement ui && ui.Visibility != Visibility.Visible)
            return;
        if (element is TextBlock text)
            texts.Add(text.Text);
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            Collect(VisualTreeHelper.GetChild(element, i), texts);
    }

    private static Task OnSta(Action action)
    {
        var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { action(); result.SetResult(true); }
            catch (Exception ex) { result.SetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }
}
