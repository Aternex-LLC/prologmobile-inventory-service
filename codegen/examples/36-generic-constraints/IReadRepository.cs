namespace Examples.Generics;

public interface IReadRepository<out T>
    where T : class
{
    T? Find(int id);
}
