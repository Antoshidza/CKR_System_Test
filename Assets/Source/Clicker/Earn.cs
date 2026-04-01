using R3;

namespace Source.Clicker
{
    public class Earn
    {
        private readonly Gold _gold;
        private readonly Energy _energy;
        private readonly Subject<Unit> _performed = new();

        public readonly ReadOnlyReactiveProperty<bool> CanPerform;
        public Observable<Unit> Performed => _performed;
        public double GoldAmountPerEarn;
        public double EnergyCostPerEarn;

        public Earn(Gold gold, Energy energy, double goldAmountPerEarn = 1, double energyCostPerEarn = 1)
        {
            _gold = gold;
            _energy = energy;
            
            GoldAmountPerEarn = goldAmountPerEarn;
            EnergyCostPerEarn = energyCostPerEarn;

            CanPerform = _energy.Current.Select(value => value >= EnergyCostPerEarn).ToReadOnlyReactiveProperty();
        }

        public bool TryPerform()
        {
            if(!CanPerform.CurrentValue) return false;
            
            _energy.Change(-EnergyCostPerEarn);
            _gold.Value += GoldAmountPerEarn;
            _performed.OnNext(Unit.Default);
            return true;
        }
    }
}