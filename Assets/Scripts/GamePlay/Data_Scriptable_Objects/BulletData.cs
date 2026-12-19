using UnityEngine;

[CreateAssetMenu(fileName = "NewBuletData", menuName = "Data/BulletData")]
public class BulletData : ScriptableObject
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private int damage = 50;
    [SerializeField] private float maxDistance = 100f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField, Range(0f, 1f)] private float minDamageMultiplier = 0.25f;

    public float Speed => speed;
    public int Damage => damage;
    public float MaxDistance => maxDistance;
    public float LifeTime => lifeTime;
    public float MinDamageMultiplier => minDamageMultiplier;
}
