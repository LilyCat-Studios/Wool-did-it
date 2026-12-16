namespace Code.Scripts.GameManager
{
    public class Solution
    {
        public SheepColor SheepColor { get; }
        public Weapon Weapon { get; }
        public MurderLocation Location { get; }

        public Solution(
            SheepColor sheepColor,
            Weapon weapon,
            MurderLocation location)
        {
            SheepColor = sheepColor;
            Weapon = weapon;
            Location = location;
        }
    }
}