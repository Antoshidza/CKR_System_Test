using R3;

namespace Source.Clicker
{
    public class Gold : ReactiveProperty<double> 
    {
        public Gold(double value = 0d) : base(value) {}
    }
}