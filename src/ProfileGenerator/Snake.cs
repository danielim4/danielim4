using System.Text;

static class Snake
{
    public static string Render(Day[] days, bool dark)
    {
        string[] palette = dark
            ? ["#26292f","#594614","#997300","#d6ab22","#ffe680"]
            : ["#ebedf0","#fff3b0","#ffdf66","#d4a017","#997300"];
        string gold = dark ? "#ffd700" : "#997300";
        int start = (int)days[0].Date.DayOfWeek;
        int peak = Math.Max(1, days.Max(d => d.Count));
        int Level(int i) => (int)Math.Ceiling(days[i].Count * 4.0 / peak);

        // Visit active days in week order. Enter each week at the closest end
        // of its active range, so the head never doubles back inside a column.
        var path = new StringBuilder("M8 56");
        int x = 8, y = 56, distance = 0;
        void Move(int tx, int ty)
        {
            distance += Math.Abs(tx-x) + Math.Abs(ty-y);
            path.Append($"H{tx}V{ty}");
            (x,y) = (tx,ty);
        }
        var hits = new Dictionary<int,int>();
        var active = Enumerable.Range(0,days.Length).Where(i => days[i].Count>0);
        foreach (var week in active.GroupBy(i => (i+start)/7))
        {
            int Row(int i) => 8 + (i+start)%7*16;
            int col = 24 + week.Key*16;
            bool down = Math.Abs(y-Row(week.First())) <= Math.Abs(y-Row(week.Last()));
            int entry = Row(down ? week.First() : week.Last());
            Move(col-16,entry);
            foreach (var i in down ? week.AsEnumerable() : week.Reverse())
            {
                Move(col,Row(i));
                hits[i] = distance;
            }
        }
        Move(872,128);
        Move(8,56);
        double duration = distance / 115.0;
        var body = new StringBuilder();
        for (int i=0; i<days.Length; i++)
        {
            int cx = 24 + (i+start)/7*16, cy = 8 + (i+start)%7*16;
            string color = palette[Level(i)];
            body.Append($"<rect x='{cx-6}' y='{cy-6}' width='12' height='12' rx='3' fill='{color}'>");
            if (hits.TryGetValue(i,out int at))
            {
                // Refill in reverse column order as the snake travels home.
                double hit = (double)at/distance;
                double restore = 1.0-(cx-8+72.0)/distance;
                body.Append($"<animate attributeName='fill' values='{color};{palette[0]};{color};{color}' keyTimes='0;{hit:F6};{restore:F6};1' calcMode='discrete' begin='-1s' dur='{duration:F3}s' repeatCount='indefinite'/>");
            }
            body.Append("</rect>");
        }
        for (int i=5; i>=0; i--)
        {
            int size = 14-i;
            body.Append($"<rect x='{-size/2.0}' y='{-size/2.0}' width='{size}' height='{size}' rx='4' fill='{gold}' opacity='{1-i*.085}'>" +
                $"<animateMotion path='{path}' dur='{duration:F3}s' begin='{-1+i*14/115.0:F4}s' repeatCount='indefinite'/></rect>");
        }
        return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 880 138'><title>Contribution Snake</title>{body}</svg>\n";
    }
}
