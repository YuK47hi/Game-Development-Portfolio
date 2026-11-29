using System;
using System.Collections.Generic;
//ガチャ実行時にサーバーへ送信するリクエストデータ
[Serializable]
public class GachaExecRequest
{
    public int gachaId;　// 実行するガチャID
    public int count;   // 抽選回数(1または、10) 　
}
//抽選されたアイテム1件分の結果データ
[Serializable]
public class GachaItemResult
{
    public int itemId; // アイテムID
    public string name; // アイテム名
    public int rarity; // レアリティ（例：3=R, 4=SR, 5=SSR)
    public int count; // 獲得数
    public bool isNew; // 新規獲得かどうか（true=初獲得、false=所持済み） 
}
//ガチャ実行後にサーバーから返ってくるレスポンスデータ
[Serializable]
public class GachaExecResponse
{
    public List<GachaItemResult> results = new List<GachaItemResult>(); // 抽選結果の一覧
    public int remainingFreeGem; // 抽選後の無償ジェム残高
    public int remainingPaidGem; // 抽選後の有償ジェム残高
    public int pityCount; //現在の天井カウント数
}