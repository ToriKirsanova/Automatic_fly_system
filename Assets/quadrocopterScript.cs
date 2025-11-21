using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Threading;

public class quadrocopterScript : MonoBehaviour
{
    //фактические параметры
    private GameObject player;
    private double pitch; //Тангаж
    private double roll; //Крен
    private double yaw; //Рыскание
    public double throttle; //Газ, газ мы задаем извне, поэтому он public
    public double step = 1; //на сколько будет сдвигаться по осям
    public int accuracy = 1; //точность округления высоты
    public double pressure = 760;
    public int sleep = 1000;
    public float height; 
    //требуемые параметры
    public double targetPitch;
    public double targetRoll;
    public double targetYaw;
    public int h = 2;

  
 
    private PID pitchPID = new PID(100, 0, 20);
    private PID rollPID = new PID(100, 0, 20);
    private PID yawPID = new PID(50, 0, 50);

    private Quaternion prevRotation = new Quaternion(0, 1, 0, 0);

    void readRotation()
    {


        Vector3 rot = GameObject.Find("Frame").GetComponent<Transform>().rotation.eulerAngles;
        pitch = rot.x;
        yaw = rot.y;
        roll = rot.z;

    }

    //функция стабилизации квадрокоптера
    void stabilize()
    {


        double dPitch = targetPitch - pitch;
        double dRoll = targetRoll - roll;
        double dYaw = targetYaw - yaw;

        dPitch -= Math.Ceiling(Math.Floor(dPitch / 180.0) / 2.0) * 360.0;
        dRoll -= Math.Ceiling(Math.Floor(dRoll / 180.0) / 2.0) * 360.0;
        dYaw -= Math.Ceiling(Math.Floor(dYaw / 180.0) / 2.0) * 360.0;

        //1 и 2 мотор впереди
        //3 и 4 моторы сзади
        double motor1power = throttle;
        double motor2power = throttle;
        double motor3power = throttle;
        double motor4power = throttle;


        double powerLimit = throttle > 20 ? 20 : throttle;

        //управление тангажем:
        double pitchForce = -pitchPID.calc(0, dPitch / 180.0);
        pitchForce = pitchForce > powerLimit ? powerLimit : pitchForce;
        pitchForce = pitchForce < -powerLimit ? -powerLimit : pitchForce;
        motor1power += pitchForce;
        motor2power += pitchForce;
        motor3power += -pitchForce;
        motor4power += -pitchForce;

        //управление креном:
        double rollForce = -rollPID.calc(0, dRoll / 180.0);
        rollForce = rollForce > powerLimit ? powerLimit : rollForce;
        rollForce = rollForce < -powerLimit ? -powerLimit : rollForce;
        motor1power += rollForce;
        motor2power += -rollForce;
        motor3power += -rollForce;
        motor4power += rollForce;

        //управление рысканием:
        double yawForce = yawPID.calc(0, dYaw / 180.0);
        yawForce = yawForce > powerLimit ? powerLimit : yawForce;
        yawForce = yawForce < -powerLimit ? -powerLimit : yawForce;
        motor1power += yawForce;
        motor2power += -yawForce;
        motor3power += yawForce;
        motor4power += -yawForce;

        GameObject.Find("Motor1").GetComponent<motorScript>().power = motor1power;
        GameObject.Find("Motor2").GetComponent<motorScript>().power = motor2power;
        GameObject.Find("Motor3").GetComponent<motorScript>().power = motor3power;
        GameObject.Find("Motor4").GetComponent<motorScript>().power = motor4power;
    }

    void move()
    {
        player = GameObject.FindWithTag("Player");
        height = (float)System.Math.Round(player.transform.position.y - 0.1, accuracy);// высота высчитывается через движок Unity
        pressure = ((760 - player.transform.position.y / 10.5) * 133.321995);
        if (Input.GetKeyDown(KeyCode.W))
        {
            throttle += step;
        }
        else if (Input.GetKeyDown(KeyCode.A))
        {
            targetYaw -= step;
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            throttle -= step;
        }
        else if (Input.GetKeyDown(KeyCode.D))
        {
            targetYaw += step;
        }
        else if (Input.GetKeyDown(KeyCode.Q))
        {
            targetRoll -= step;
        }
        else if (Input.GetKeyDown(KeyCode.E))
        {
            targetRoll += step;
        }
        bool res = goingUp(height, pressure);
        bool dow = goingDown(height, pressure);
        Debug.Log(res);
        Debug.Log(dow);
        if (res)
        {
            Debug.Log(throttle);
            throttle += 5;
            Debug.Log(throttle);
            Invoke("up", 1);
        }
        if (dow)
        {
            Debug.Log(throttle);
            throttle -= 5;
            Debug.Log(throttle);
            Invoke("down", 1);
        }
    }

    void up()
    {
        throttle -= 5;
        Debug.Log("вычел");
        Debug.Log(throttle);
    }

    void down()
    {
        throttle += 5;
        Debug.Log("прибавил");
        Debug.Log(throttle);
    }

    void FixedUpdate()
    {
        readRotation();
        stabilize();
        move();
    }

    bool goingUp(double height, double pressure)
    {
        Debug.Log("проверяюV");
        if (pressure > 101130) // высота 15 м
        { Debug.Log(height < 15.0);
        if (height < h)
            return true;
        }    
        return false;
    }

    bool goingDown(float height, double pressure)
    {
        Debug.Log("проверяю");
        if (pressure < 100945) // высота 30 м
             return true;
        return false;
    }


}

public class PID
{

    private double P;
    private double I;
    private double D;

    private double prevErr;
    private double sumErr;

    public PID(double P, double I, double D)
    {
        this.P = P;
        this.I = I;
        this.D = D;
    }

    public double calc(double current, double target)
    {

        double dt = Time.fixedDeltaTime;

        double err = target - current;
        this.sumErr += err;

        double force = this.P * err + this.I * this.sumErr * dt + this.D * (err - this.prevErr) / dt;

        this.prevErr = err;
        return force;
    }

};

