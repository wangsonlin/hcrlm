using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
[CreateAssetMenu(menuName = "Game/关卡定义", fileName = "Scene")]
public class LevelSceneData : ScriptableObject
{    // Start is called before the first frame update

    public List<Sceneset> scenesets;
}

[System.Serializable]//代表此类可以被序列化,方便List<T>索引
public class Sceneset
{
   public string Scenename;//实际场景名
    public string chinesename;//中文名
   public List<Levelset> levelsets;//默认5关
}

[System.Serializable]//代表此类可以被序列化,方便List<T>索引
public class Levelset
{

    public Vector3 rolespawn;//当前关卡角色初始点
   public int EnemyLevel;//怪物等级
   public int Enemynum;//怪物数量
   public List<EnemySpawn> enemySpawns;//当前关卡的怪物数量和怪物产生点
}


[System.Serializable]
public class EnemySpawn//怪物产生点和资源
{
   public GameObject gameObject;//怪物预制体资源

   public  Vector3 spawn;//产生点
}