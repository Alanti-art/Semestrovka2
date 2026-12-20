using CoupGame.Shared;
using static CoupGame.Server.CoupTypes;
using static CoupGame.Server.GameEngine;
public class GameState
{

    private static readonly string[] palette =
    {
        "#E74C3C", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C"
    };


    public enum JoinError
    {
        None,
        GameFull,
        NameTaken,
        EmailTaken,
        NoFreeColor
    }


    private readonly List<Player> players = new();
    
    private readonly object _lock = new();

 
    public List<Player>? AddPlayer(Player player, out JoinError error)
    {
        lock (_lock)
        {
            if (players.Count >= 4)
            {
                error = JoinError.GameFull;
                return null;
            }

            foreach (Player p in players)                     
            {
                if (string.Equals(p.Email, player.Email, StringComparison.OrdinalIgnoreCase))
                {
                    error = JoinError.EmailTaken;
                    return null;

                }
                if (string.Equals(p.Name, player.Name, StringComparison.OrdinalIgnoreCase))
                {
                    error = JoinError.NameTaken;
                    return null;
                }
            }


            string? color = palette.FirstOrDefault(c => !players.Any(p => p.Color == c));
            if (color == null)
            {
                error = JoinError.NoFreeColor;
                return null;

            }

            player.Color = color;
            players.Add(player);

            error = JoinError.None;
            return players.ToList();
        }
    }

    public List<Player> RemovePlayer(string playerId)
    {
        lock (_lock)
        {
            Player? p = players.FirstOrDefault(x => x.Id == playerId);
            if (p != null) players.Remove(p);

          
          

            return players.ToList();
        }
    }

    

    public List<Player> GetPlayers()
    {
        lock (_lock)
        {
            return players.ToList();
        }
    }


    


  
}