namespace Examples.Contracts;

public interface IRateTable
{
    decimal RateFor(string region);
}
