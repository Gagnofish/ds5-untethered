// SPDX-License-Identifier: GPL-3.0-or-later
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Kopru.App.Services;
using Kopru.App.ViewModels;
using Kopru.App.Views;

namespace Kopru.App.Tests;

public class KeyboardMouseFeedbackTests
{
	[Fact]
	public void MouseFiltersJitterButKeepsSlowMotionAndClicks()
	{
		KeyboardMouseFeedback.MouseMotion mouse = new();
		Assert.False(mouse.Active(1, 0, false, 1, 0, 1));
		Assert.False(mouse.Active(1, 0, false, -1, 0, 2));
		Assert.False(mouse.Active(1, 0, false, 2, 0, 3));
		Assert.False(mouse.Active(1, 0, false, 1, 0, 100));
		Assert.False(mouse.Active(1, 0, false, 1, 0, 102));
		Assert.True(mouse.Active(1, 0, false, 1, 0, 104));
		Assert.True(mouse.Active(1, 1, false, 0, 0, 105));
		Assert.False(mouse.Active(1, 2, false, 0, 0, 106));
		Assert.True(mouse.Active(1, 0x400, false, 0, 0, 107));
		Assert.False(mouse.Active(1, 0, true, 200, 100, 108));
		Assert.False(mouse.Active(1, 0, true, 200, 100, 109));
		Assert.True(mouse.Active(1, 0, true, 204, 100, 110));
	}

	[Theory]
	[InlineData(1, 2)] // Left down, left up
	[InlineData(0x400, 0)] // Wheel, stationary report
	public void AbsoluteClickOrWheelUpdatesThePosition(ushort active, ushort next)
	{
		KeyboardMouseFeedback.MouseMotion mouse = new();
		Assert.False(mouse.Active(1, 0, true, 100, 100, 0));
		Assert.True(mouse.Active(1, active, true, 500, 100, 10));
		// After the controller takes over, releasing at the same position must not pause it again.
		Assert.False(mouse.Active(1, next, true, 500, 100, 500));
		Assert.True(mouse.Active(1, 0, true, 500, 104, 501));
	}

	[Fact]
	public void FirstAbsoluteClickCountsAndSetsThePosition()
	{
		KeyboardMouseFeedback.MouseMotion mouse = new();
		Assert.True(mouse.Active(1, 1, true, 100, 100, 0));
		Assert.True(mouse.Active(1, 0, true, 104, 100, 1));
	}

	[Fact]
	public void SwitchingAbsoluteDevicesDoesNotLookLikeMotion()
	{
		KeyboardMouseFeedback.MouseMotion mouse = new();
		Assert.False(mouse.Active(1, 0, true, 100, 100, 0));
		Assert.False(mouse.Active(2, 0, true, 600, 300, 1));
		Assert.False(mouse.Active(1, 0, true, 100, 100, 2));
		Assert.True(mouse.Active(1, 0, true, 104, 100, 3));
		Assert.True(mouse.Active(2, 1, true, 600, 300, 4));
		Assert.True(mouse.Active(1, 0x800, true, 100, 100, 5));
	}

	[Fact]
	public void RelativeMotionAccumulatesOnlyOnTheSameDevice()
	{
		KeyboardMouseFeedback.MouseMotion mouse = new();
		Assert.False(mouse.Active(1, 0, false, 2, 0, 0));
		Assert.False(mouse.Active(2, 0, false, 1, 0, 1));
		Assert.True(mouse.Active(2, 0, false, 2, 0, 2));
		Assert.True(mouse.Active(1, 0, false, 0, 3, 3));
	}

	[AvaloniaFact]
	public void HapticsSwitchIsOptInAndSaved()
	{
		(MainWindowViewModel vm, FakeControllerService fake) = SettingsFitTests.FullCase("en");
		var window = new MainWindow { DataContext = vm, Width = 1152, Height = 700 };
		window.Show();
		vm.OpenSettingsAt(SettingsViewModel.HapticsTab);
		FitCheck.Settle(window);
		ToggleSwitch toggle = window.GetVisualDescendants().OfType<ToggleSwitch>().Single(t => t.Name == "KeyboardMouseFeedbackSwitch");
		Assert.False(toggle.IsChecked);
		toggle.IsChecked = true;
		Assert.True(vm.Settings.PauseFeedbackOnKeyboardMouse);
		Assert.True(vm.Settings.ToAppSettings().PauseFeedbackOnKeyboardMouse);
		window.Close();
		fake.Dispose();
	}
}
