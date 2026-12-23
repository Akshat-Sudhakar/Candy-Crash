using UnityEngine;

public class Candy : MonoBehaviour
{
    public int x;
    public int y;
    public string candyType;

    private Vector2 targetPos;
    private Animator anim;
    private const float moveSpeed = 14f;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Init(int _x, int _y, string _type, Vector2 _worldPos)
    {
        x = _x;
        y = _y;
        candyType = _type;
        targetPos = _worldPos;
    }

    public void SetGridPos(int _x, int _y, Vector2 _worldPos)
    {
        x = _x;
        y = _y;
        targetPos = _worldPos;
    }

    void Update()
    {
        if (Vector2.Distance(transform.position, targetPos) > 0.01f)
        {
            transform.position = Vector2.Lerp(transform.position, targetPos, moveSpeed * Time.deltaTime);
        }
        else
        {
            transform.position = targetPos;
        }
    }

    public void PopAndDestroy()
    {
        if (anim != null)
        {
            anim.SetTrigger("Pop");
        }
        Destroy(gameObject, 0.46f);
    }
}
