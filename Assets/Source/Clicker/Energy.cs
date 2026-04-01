using R3;
using Source.Common.Optional;
using Unity.Mathematics;

namespace Source.Clicker
{
    public class Energy
    {
        private readonly ReactiveProperty<double> _current;
        private readonly ReactiveProperty<double> _max;
        
        public ReadOnlyReactiveProperty<double> Current => _current;
        public ReadOnlyReactiveProperty<double> Max => _max;

        public Energy(Option<double> initial, double max)
        {
            _current = new(initial.IsSome ? initial.Value : max);
            _max = new(max);
        }

        public void Change(double value) => 
            _current.Value = math.clamp(_current.Value + value, 0, _max.Value);

        public void SetMax(double value)
        {
            _max.Value = value;
            if (_current.Value > _max.Value)
                _current.Value = _max.Value;
        }
    }
}