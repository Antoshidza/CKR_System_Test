using R3;

namespace Source.Common.UI.Tabs
{
    public class UiTabs<T> : ReactiveProperty<T>
    {
        public UiTabs(T value = default) : base(value) {}
    }
}