namespace RaccoonFeast
{
    public class PlayerAwardResult
    {
        public string AwardName;
        public string Description;
        public PlayerStats Winner;
        public int Value;

        public PlayerAwardResult(string awardName, string description, PlayerStats winner, int value)
        {
            AwardName = awardName;
            Description = description;
            Winner = winner;
            Value = value;
        }
    }
}