﻿using System.Linq;
using R3;
using UnityEngine;

namespace Source.Tabs
{
    public class TabsView : MonoBehaviour
    {
        [SerializeField] private Tab[] _tabs;

        private readonly Subject<(ETabs tabKind, bool isActive)> _tabSetActive = new();

        public Observable<(ETabs tabKind, bool isActive)> TabSetActive => _tabSetActive;

        private void Start()
        {
            for (var i = 0; i < _tabs.Length; i++)
            {
                var tab = _tabs[i];
                tab.OnValueChanged
                    .Subscribe(isActive => _tabSetActive.OnNext((tab.Kind, isActive)))
                    .AddTo(this);
            }
        }

        public void SetTabActive(ETabs tabKind, bool isActive) => 
            SetTabActiveInternal(tabKind, isActive);

        private void SetTabActiveInternal(ETabs tabKind, bool isActive)
        {
            if (!isActive)
            {
                _tabs.Single(tab => tab.Kind == tabKind).SetValue(false, false);
                return;
            }

            for (var i = 0; i < _tabs.Length; i++)
            {
                var tab = _tabs[i];
                tab.SetValue(tab.Kind == tabKind, false);
            }
        }
    }
}
