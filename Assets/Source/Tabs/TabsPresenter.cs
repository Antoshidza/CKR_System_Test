using System;
using R3;

namespace Source.Tabs
{
    public class TabsPresenter : IDisposable
    {
        private readonly IDisposable _sub;
        
        public TabsPresenter(Tabs tabs, TabsView tabsView)
        {
            var tabsSub = tabs.Subscribe(tabKind => tabsView.SetTabActive(tabKind, true));
            var tabsViewSub = tabsView.TabSetActive
                .Where(tabEvent => tabEvent.isActive)
                .Subscribe(tabEvent => tabs.Value = tabEvent.tabKind);
            
            _sub = Disposable.Combine(tabsSub, tabsViewSub);
        }

        public void Dispose() => 
            _sub.Dispose();
    }
}