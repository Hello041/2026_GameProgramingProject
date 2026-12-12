public enum ResetScope
{
    Respawn,
    Room,
    Stage,
    Full
}

// 구현체는 OnEnable에서 GameRoot.Register, OnDisable에서 GameRoot.Unregister를 호출한다.
public interface IResettable
{
    void OnReset(ResetScope scope);
}
