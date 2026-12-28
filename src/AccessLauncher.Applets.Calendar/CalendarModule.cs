using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Calendar, rewritten for Kenneth: a list of days for the
// month, events for the selected day, everything announced.
internal sealed class CalendarModule
{
    private readonly ICalendarEventStorage _storage;
    private readonly Func<bool> _menuMode;
    private TextBlock? _monthHeader;
    private ListBox? _daysList;
    private TextBlock? _selectedDateText;
    private ListBox? _eventsList;
    private TextBlock? _eventDetailText;
    private Action<string> _announce = _ => { };
    private DateTime _selectedDate = DateTime.Today;
    private List<CalendarEvent> _dayEvents = new();
    private bool _confirmingDelete;

    private readonly bool _standalone;
    private readonly Func<AppSettings>? _getSettings;
    private readonly Action<Action<AppSettings>>? _updateSettings;

    public CalendarModule(
        ICalendarEventStorage storage,
        Func<bool>? menuMode = null,
        Func<AppSettings>? getSettings = null,
        Action<Action<AppSettings>>? updateSettings = null,
        bool standalone = false)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _menuMode = menuMode ?? (() => false);
        _standalone = standalone;
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    public void Enter(
        TextBlock monthYearHeader,
        ListBox dayCellsList,
        TextBlock selectedDateText,
        ListBox eventsList,
        TextBlock eventDetailText,
        Action<string> announce)
    {
        _monthHeader = monthYearHeader;
        _daysList = dayCellsList;
        _selectedDateText = selectedDateText;
        _eventsList = eventsList;
        _eventDetailText = eventDetailText;
        _announce = announce;
        _selectedDate = DateTime.Today;
        Rebuild(announce: false);
        FocusDay();
        var announceToday = _getSettings?.Invoke().CalendarAnnounceToday ?? true;
        var escapeText = _standalone
            ? "Escape closes When Is It."
            : "Escape for the main menu.";
        _announce(_menuMode()
            ? announceToday
                ? $"Calendar menu. {DescribeSelectedDay()} Arrows move by day and week, A adds an event, T announces today, Enter hears the day's events. {escapeText}"
                : $"Calendar menu. Arrows move by day and week, A adds an event, T announces today, Enter hears the day's events. {escapeText}"
            : announceToday ? $"When Is It. {DescribeSelectedDay()}" : "When Is It.");
    }

    public void RestoreFocus() => FocusDay();

    public bool CanLeave() => true;

    public bool HandleInput(Key key, ModifierKeys modifiers)
    {
        if ((key == Key.OemComma && modifiers.HasFlag(ModifierKeys.Control)) ||
            (_menuMode() && modifiers == ModifierKeys.None && key == Key.O))
        {
            ShowCalendarSettings();
            return true;
        }

        if (modifiers.HasFlag(ModifierKeys.Control) && key == Key.N)
        {
            AddEvent();
            return true;
        }

        // Classic mode letters: A add event, D delete event.
        if (_menuMode() && modifiers == ModifierKeys.None && key == Key.A)
        {
            AddEvent();
            return true;
        }

        if (_menuMode() && modifiers == ModifierKeys.None && key == Key.D &&
            _eventsList?.IsKeyboardFocused == true)
        {
            DeleteSelectedEvent();
            return true;
        }

        switch (key)
        {
            case Key.Left:
                MoveDays(-1);
                return true;
            case Key.Right:
                MoveDays(1);
                return true;
            case Key.Up when _daysList?.IsKeyboardFocused == true:
                MoveDays(-7);
                return true;
            case Key.Down when _daysList?.IsKeyboardFocused == true:
                MoveDays(7);
                return true;
            case Key.PageUp:
                MoveMonths(-1);
                return true;
            case Key.PageDown:
                MoveMonths(1);
                return true;
            case Key.Home:
                _selectedDate = DateTime.Today;
                Rebuild(announce: true);
                FocusDay();
                return true;
            case Key.Enter when _daysList?.IsKeyboardFocused == true:
                if (_dayEvents.Count > 0)
                {
                    _eventsList?.Focus();
                    if (_eventsList is not null)
                    {
                        _eventsList.SelectedIndex = 0;
                    }

                    _announce($"{_dayEvents.Count} events on {LongDate(_selectedDate)}. {_dayEvents[0].DisplayText}");
                }
                else
                {
                    _announce($"No events on {LongDate(_selectedDate)}. Control N adds one.");
                }

                return true;
            case Key.F6:
                if (_eventsList?.IsKeyboardFocused == true)
                {
                    FocusDay();
                }
                else if (_dayEvents.Count > 0)
                {
                    _eventsList?.Focus();
                    if (_eventsList is not null && _eventsList.SelectedIndex < 0)
                    {
                        _eventsList.SelectedIndex = 0;
                    }
                }

                return true;
            case Key.Delete when _eventsList?.IsKeyboardFocused == true:
                DeleteSelectedEvent();
                return true;
            case Key.T:
                _announce($"Today is {LongDate(DateTime.Today)}. {DescribeSelectedDay()}");
                return true;
            default:
                return false;
        }
    }

    private void MoveDays(int days)
    {
        _selectedDate = _selectedDate.AddDays(days);
        Rebuild(announce: true);
        FocusDay();
    }

    private void MoveMonths(int months)
    {
        _selectedDate = _selectedDate.AddMonths(months);
        Rebuild(announce: true);
        FocusDay();
    }

    private void Rebuild(bool announce)
    {
        var year = _selectedDate.Year;
        var month = _selectedDate.Month;
        var monthEvents = _storage.GetEventsForMonth(year, month);
        var daysInMonth = DateTime.DaysInMonth(year, month);

        if (_monthHeader is not null)
        {
            _monthHeader.Text = _selectedDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
        }

        if (_daysList is not null)
        {
            _daysList.ItemsSource = Enumerable.Range(1, daysInMonth)
                .Select(day =>
                {
                    var date = new DateTime(year, month, day);
                    var count = monthEvents.Count(e => e.Date.Date == date);
                    var label = date.ToString("dddd, MMMM d", CultureInfo.CurrentCulture);
                    if (date == DateTime.Today)
                    {
                        label += ", today";
                    }

                    if (count == 1)
                    {
                        label += ", 1 event";
                    }
                    else if (count > 1)
                    {
                        label += $", {count} events";
                    }

                    return label;
                })
                .ToList();
            _daysList.SelectedIndex = _selectedDate.Day - 1;
        }

        _dayEvents = _storage.GetEventsForDate(_selectedDate).ToList();
        if (_eventsList is not null)
        {
            _eventsList.ItemsSource = _dayEvents.Select(e => e.DisplayText).ToList();
        }

        if (_selectedDateText is not null)
        {
            _selectedDateText.Text = LongDate(_selectedDate);
        }

        if (_eventDetailText is not null)
        {
            _eventDetailText.Text = _dayEvents.Count == 0
                ? "No events"
                : string.Join("; ", _dayEvents.Select(e => e.DisplayText));
        }

        _confirmingDelete = false;
        if (announce)
        {
            _announce(DescribeSelectedDay());
        }
    }

    private string DescribeSelectedDay() =>
        _dayEvents.Count == 0
            ? $"{LongDate(_selectedDate)}. No events."
            : $"{LongDate(_selectedDate)}. {_dayEvents.Count} events: {string.Join("; ", _dayEvents.Select(e => e.DisplayText))}.";

    private static string LongDate(DateTime date) =>
        date.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture);

    private void FocusDay()
    {
        if (_daysList is null)
        {
            return;
        }

        _daysList.SelectedIndex = _selectedDate.Day - 1;
        _daysList.UpdateLayout();
        if (_daysList.ItemContainerGenerator.ContainerFromIndex(_selectedDate.Day - 1) is ListBoxItem item)
        {
            item.Focus();
        }
        else
        {
            _daysList.Focus();
        }
    }

    private void AddEvent()
    {
        var dialog = new AddEventDialog(_selectedDate)
        {
            Owner = _daysList is null ? null : Window.GetWindow(_daysList)
        };
        if (dialog.ShowDialog() == true)
        {
            _storage.AddEvent(new CalendarEvent
            {
                Title = dialog.EventTitle,
                Date = _selectedDate,
                Time = dialog.EventTime
            });
            Rebuild(announce: false);
            FocusDay();
            _announce($"Event added. {DescribeSelectedDay()}");
        }
        else
        {
            FocusDay();
        }
    }

    private void DeleteSelectedEvent()
    {
        var index = _eventsList?.SelectedIndex ?? -1;
        if (index < 0 || index >= _dayEvents.Count)
        {
            return;
        }

        var target = _dayEvents[index];
        if ((_getSettings?.Invoke().CalendarConfirmDelete ?? true) && !_confirmingDelete)
        {
            _confirmingDelete = true;
            _announce($"Press Delete again to remove {target.DisplayText}.");
            return;
        }

        _storage.DeleteEvent(target.Id);
        Rebuild(announce: false);
        FocusDay();
        _announce($"Removed {target.Title}. {DescribeSelectedDay()}");
    }

    private void ShowCalendarSettings()
    {
        if (_getSettings == null || _updateSettings == null)
        {
            return;
        }

        AppletSettingsDialog.Show(
            "When Is It Settings",
            new[]
            {
                new AppletSettingOption
                {
                    Label = "Announce today when opening",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().CalendarAnnounceToday ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.CalendarAnnounceToday = value == "On")
                },
                new AppletSettingOption
                {
                    Label = "Confirm before deleting an event",
                    Choices = new[] { "On", "Off" },
                    GetValue = () => _getSettings().CalendarConfirmDelete ? "On" : "Off",
                    SetValue = value => _updateSettings(s => s.CalendarConfirmDelete = value == "On")
                }
            },
            _announce);
        FocusDay();
    }
}
