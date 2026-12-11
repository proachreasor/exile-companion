using CommunityToolkit.Mvvm.ComponentModel;

namespace ExileCompanion.Desktop.ViewModels;

/// <summary>
/// Stands in for a section that is planned but not yet built.
/// </summary>
/// <param name="title">The section title.</param>
/// <param name="description">A short description of what the section will provide.</param>
public sealed class PlaceholderViewModel(string title, string description) : ObservableObject
{
	/// <summary>
	/// Gets the section title.
	/// </summary>
	public string Title { get; } = title;

	/// <summary>
	/// Gets a short description of what the section will provide.
	/// </summary>
	public string Description { get; } = description;
}
