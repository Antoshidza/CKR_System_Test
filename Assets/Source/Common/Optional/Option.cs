using System;

namespace Source.Common.Optional
{
    [Serializable]
    public struct Option<T>
    {
        public bool IsSome;
        public T Value;

        public static Option<T> None => default;
        
        public static Option<T> Some(T value)
        {
            return new Option<T> 
            {
                IsSome = true,
                Value = value,
            };
        }
    }
}