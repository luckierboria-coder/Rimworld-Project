using System;
namespace Allen.HDSO
{
    // These arrays are passed ONLY into reviewed Copy()-owning consumers.
    // Never return them to the game in any other context.
    public static class BudgetVectors
    {
        private static readonly long[] One = {4096,32768,8192,100000,262144,262144,262144,200,262144};
        private static readonly long[] Two = Multiply(One,2);
        private static readonly long[] Six = Multiply(One,6);
        private static long[] Multiply(long[] source,int factor)
        {
            var copy = (long[])source.Clone();
            for(int i=0;i<copy.Length;i++) copy[i] *= factor;
            return copy;
        }
        public static long[] Atomic() => One;
        public static long[] Scale(long[] value,int count)
        {
            if (ReferenceEquals(value,One))
            {
                if(count==2) return Two;
                if(count==6) return Six;
            }
            return Multiply(value,count);
        }
    }
}