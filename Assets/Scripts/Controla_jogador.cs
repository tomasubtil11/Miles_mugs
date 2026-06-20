using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.InputSystem;



public class Player : MonoBehaviour

{

    public GameObject SpritePlayer;

    public float Velocidade;

    void Start()



    {



    }



    void Update()

    {

        if (Keyboard.current.anyKey.isPressed == false)

        {

            SpritePlayer.GetComponent<Animator>().Play("idle");

        }



        // esquerda 

        if (Keyboard.current.aKey.wasPressedThisFrame)

        {

            SpritePlayer.GetComponent<Animator>().Play("esq");

        }

        if (Keyboard.current.aKey.IsPressed())

        {

            this.transform.Translate(-Velocidade * Time.deltaTime, 0, 0);

        }





        // direita 

        if (Keyboard.current.dKey.wasPressedThisFrame)

        {

            SpritePlayer.GetComponent<Animator>().Play("dir");

        }

        if (Keyboard.current.dKey.IsPressed())

        {

            this.transform.Translate(+Velocidade * Time.deltaTime, 0, 0);

        }





        // cima 

        if (Keyboard.current.wKey.wasPressedThisFrame)

        {

            SpritePlayer.GetComponent<Animator>().Play("cima");

        }

        if (Keyboard.current.wKey.IsPressed())

        {

            this.transform.Translate(0, +Velocidade * Time.deltaTime, 0);

        }





        // baixo 

        if (Keyboard.current.sKey.wasPressedThisFrame)

        {

            SpritePlayer.GetComponent<Animator>().Play("baixo");

        }

        if (Keyboard.current.sKey.IsPressed())

        {

            this.transform.Translate(0, -Velocidade * Time.deltaTime, 0);

        }

    }

}