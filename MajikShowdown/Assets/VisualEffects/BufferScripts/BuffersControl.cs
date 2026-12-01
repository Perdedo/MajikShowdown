using System.Collections.Generic;
using System;
using System.Collections;
using UnityEngine;

public class BuffersControl : MonoBehaviour
{    
    public static BuffersControl Instance;
    [SerializeField] private List<ElementBuffers> buffers = new List<ElementBuffers>();
    void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public int SpawnEffect(Elements element, SpellTypes type, Transform place, float size)
    {
        if(type != SpellTypes.Explosion)
        {
            int index = -1;
            for(int i = 0; i < buffers.Count; i++)
            {
                if(buffers[i].myElement == element)
                {
                    index = buffers[i].CallBuffer(type, place, size);
                    i = buffers.Count;

                }
                else if(i == buffers.Count - 1)
                {
                    Debug.LogError("VFX element don't exist");
                }
            }
            return index;
        }
        else
        {
            Debug.LogError("Wrong function for explosion");
            return 0;
        }
       
    }
    public int SpawnEffect(Elements element, SpellTypes type, Transform place, float size, float time)
    {
        int index = -1;

        size = size + (time/1000);//time < 10 ? size + (time/1000): size + (time/1000);
        for(int i = 0; i < buffers.Count; i++)
        {
            if(buffers[i].myElement == element)
            {
                index = buffers[i].CallBuffer(type, place, size);
                i = buffers.Count;

            }
            else if(i == buffers.Count - 1)
            {
                Debug.LogError("VFX element don't exist");
            }
        }

        /*if(type == SpellTypes.Explosion)
        {
            StartCoroutine(RemoveExplosion(time, element, index));
        }*/
        return index;
    }
    public void UnspawnEffect(Elements element, SpellTypes type, int index)
    {
        for(int i = 0; i < buffers.Count; i++)
        {
            if(buffers[i].myElement == element)
            {
                buffers[i].UnspawnVfx(type, index);
                i = buffers.Count;
            }
        }
    }
    private IEnumerator  RemoveExplosion(float time, Elements element, int index)
    {

        yield return new WaitForSeconds(time + 2f);
        UnspawnEffect(element, SpellTypes.Explosion, index);
    }
}
