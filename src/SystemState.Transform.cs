using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class SystemState
{
    private int _transformingCounter;

    private int _transformingLength;

    public float Health { get; set; } = 1f;

    public bool IsTransforming => _transformingCounter > 0;

    public float TransformingProgress => 1f - (float)_transformingCounter / _transformingLength;

    public void StartTransforming()
    {
        _transformingLength = Random.Range(100, 200);
        _transformingCounter = _transformingLength;
    }

    public void StopTransforming()
    {
        _transformingCounter = 0;
    }

    public void UpdateTransforming()
    {
        --_transformingCounter;
    }

    public void Transform()
    {
        Stage = TransformedStage;
    }
}
