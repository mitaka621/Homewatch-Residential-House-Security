using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Homewatch.Components.Shared
{
    public class SelectionAwareDateRangePicker : MudDateRangePicker
    {
        private bool _isEndDateMissing;

        [Parameter]
        public EventCallback<bool> OnEndDateMissingChanged { get; set; }

        protected override async Task OnDayClickedAsync(DateTime dateTime)
        {
            await base.OnDayClickedAsync(dateTime);

            _isEndDateMissing = !_isEndDateMissing;

            await OnEndDateMissingChanged.InvokeAsync(_isEndDateMissing);
        }
    }
}
