using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared
{
    public class PlayerView
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Coins { get; set; }
        public int CardsCount { get; set; }                      
        public List<string> LostCards { get; set; } = new();    
        public bool IsAlive { get; set; }
    }
}
