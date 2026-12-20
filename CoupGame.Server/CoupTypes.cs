using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Server
{
    public class CoupTypes
    {
       

        public enum ResolveResult
        {
            NotReadyOrNotAlive,
            ActionDone,
            ChallengeFailed,
            ChallengeSucceeded,
            ActionBlocked,
            BlockWindowOpened,
            BlockChallengeFailed,
            BlockChallengeSucceeded
        }
    }
}
