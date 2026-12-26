using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RollABallCloud
{
    // Represents a player's cloud-saved coin balance and owned item counts
    public class PlayerEconomyData
    {
        public int Coins { get; set; }
        public int MagnetsOwned { get; set; }
        public int ExtraLivesOwned { get; set; }
        public List<string> ProcessedCoinRewardIDs { get; set; } = new(); 
    }
}
