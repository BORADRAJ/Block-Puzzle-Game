// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("HK4tDhwhKiUGqmSq2yEtLS0pLC8LOPaK/p+xNu3O7mCRcv9snTyLSVf57GAuYOy3DeUDBBRHyUVfog/plEi+OLXHeKLMlk//RmibUpHE3AA+NmodzBhEhUsvmtH1lEkarIqC8uavv1+nOOsmsyiP8ImicsMn4dVh2NKSiN+OnaTPxIXBsNgt0Ime4/tOkRBknNWOFHJ2FNaH7SraXaC5fK4tIywcri0mLq4tLSyZTZBB9CP+cLQLbMcjRq2nWg7IYY9c4v606Ce4sQhMAyHTYGyPCStKPpdK1isPslxQT1T6/ml6g8TR3H9RHP9GJeT8MAoTDMd8bq8Fd8u6f4sXC+nPB4obZE1xR6s0tsTIZAfqUSMBIOySk4PnzgrVTEbUty4vLSwt");
        private static int[] order = new int[] { 0,6,12,11,7,5,7,9,9,13,13,12,12,13,14 };
        private static int key = 44;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
