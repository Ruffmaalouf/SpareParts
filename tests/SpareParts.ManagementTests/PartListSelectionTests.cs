using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Threading;
using SpareParts.Desktop.Wpf.Management;
using SpareParts.Domain.Inventory;
using Xunit;

namespace SpareParts.ManagementTests;

/// <summary>Real WPF lists drop their selection when the server sends new rows; the chosen part must survive that.</summary>
public sealed class PartListSelectionTests
{
    [Fact]
    public void Part_request_keeps_its_matched_part_when_another_search_replaces_the_list()
    {
        OnStaThread(() =>
        {
            var api = new StubPartsApiClient { Search = Headlights };
            var feature = new PartRequestsManagementViewModel(new StubManagementFeatureContext(api));
            var box = new ComboBox { DisplayMemberPath = "Name", DataContext = feature };
            box.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Parts"));
            box.SetBinding(Selector.SelectedItemProperty, new Binding("MatchedPart") { Mode = BindingMode.TwoWay });

            Wait(feature.LoadPartsAsync());
            box.SelectedIndex = 1;
            Assert.Equal(2, feature.NewRequestPartId);
            Assert.Equal("Headlight right", feature.NewRequestPartName);

            api.Search = _ => Result(new PartSearchItemDto { Id = 9, Name = "Brake disc" });
            Wait(feature.LoadPartsAsync());

            Assert.Equal(2, feature.NewRequestPartId);
            Assert.Equal(2, (box.SelectedItem as PartDto)?.Id);
            Assert.Equal([2, 9], feature.Parts.Select(part => part.Id));
        });
    }

    [Fact]
    public void Part_being_edited_stays_with_its_typed_changes_when_the_list_is_replaced()
    {
        OnStaThread(() =>
        {
            var api = new StubPartsApiClient { Search = Headlights };
            var feature = new PartManagementViewModel(
                new StubManagementFeatureContext(api),
                new NullFilePickerService(),
                new NullUserNotificationService(),
                new NullPartWorkspaceService());
            var table = new ListBox { DataContext = feature };
            table.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("FilteredParts"));
            table.SetBinding(Selector.SelectedItemProperty, new Binding("SelectedPart") { Mode = BindingMode.TwoWay });

            Wait(feature.LoadPartsAsync());
            Assert.Null(feature.SelectedPart);

            table.SelectedIndex = 0;
            feature.NewPartName = "Headlight left, repaired";

            Wait(feature.LoadPartsAsync());
            Assert.Equal(1, feature.SelectedPart?.Id);
            Assert.Equal(1, (table.SelectedItem as PartDto)?.Id);
            Assert.Equal("Headlight left, repaired", feature.NewPartName);

            api.Search = _ => Result(new PartSearchItemDto { Id = 9, Name = "Brake disc" });
            Wait(feature.LoadPartsAsync());
            Assert.Equal(1, feature.SelectedPart?.Id);
            Assert.Equal("Headlight left, repaired", feature.NewPartName);
        });
    }

    private static PartSearchResultDto Headlights(PartSearchRequest request) => Result(
        new PartSearchItemDto { Id = 1, Name = "Headlight left" },
        new PartSearchItemDto { Id = 2, Name = "Headlight right" });

    private static PartSearchResultDto Result(params PartSearchItemDto[] parts)
        => new() { Items = parts, TotalCount = parts.Length };

    private static void Wait(Task task)
    {
        var frame = new DispatcherFrame();
        task.ContinueWith(_ => frame.Continue = false, TaskScheduler.FromCurrentSynchronizationContext());
        Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
    }

    private static void OnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            failure = Record.Exception(action);
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null)
        {
            throw new Xunit.Sdk.XunitException(failure.ToString());
        }
    }
}
