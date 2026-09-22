using UnityEngine;

namespace JigsawPuzzleGame
{
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Jigsaw Puzzle/Economy Settings")]
    public class EconomySettings : ScriptableObject
    {
        public const string ResourcesName = "EconomySettings";

        [SerializeField]
        [Min(0)]
        [Tooltip("Given to new players when no coin save exists. Change this for production.")]
        private int startingCoinBalance = 100;

        private static EconomySettings cached;

        public int StartingCoinBalance => Mathf.Max(0, startingCoinBalance);

        public static EconomySettings Current
        {
            get
            {
                if (cached == null)
                    cached = Resources.Load<EconomySettings>(ResourcesName);
                return cached;
            }
        }

        public static int GetStartingCoinBalance()
        {
            return Current != null ? Current.StartingCoinBalance : 100;
        }
    }
}
