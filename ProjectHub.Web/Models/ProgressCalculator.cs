namespace ProjectHub.Web.Models;

public static class ProgressCalculator
{
    public static int Percentage(int completed, int total) => total == 0 ? 0 : completed * 100 / total;
}
