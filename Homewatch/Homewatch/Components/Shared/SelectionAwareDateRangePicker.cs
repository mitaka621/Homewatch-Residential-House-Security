using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Homewatch.Components.Shared
{
    public class SelectionAwareDateRangePicker : MudDateRangePicker
    {
        private bool _isEndDateMissing;
        private DateTime? _shownMonth;

        [Parameter]
        public EventCallback<bool> OnEndDateMissingChanged { get; set; }

        [Parameter]
        public EventCallback<DateTime> OnShownMonthChanged { get; set; }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            var shownMonth = GetMonthStart(0);

            if (shownMonth == _shownMonth)
            {
                return;
            }

            _shownMonth = shownMonth;
            await OnShownMonthChanged.InvokeAsync(shownMonth);
        }

        protected override async Task OnDayClickedAsync(DateTime dateTime)
        {
            await base.OnDayClickedAsync(dateTime);

            _isEndDateMissing = !_isEndDateMissing;

            await OnEndDateMissingChanged.InvokeAsync(_isEndDateMissing);
        }
    }
}
