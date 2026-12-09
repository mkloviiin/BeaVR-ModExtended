using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Net.Sockets;
using System;

public class NetworkKeepAlive : MonoBehaviour
{
    [SerializeField] private float ping_interval = 5.0f;
    private NetworkManager netManager;
    private GestureDetectorXR gestureDetector;
    private bool is_running = false;
    
    void Start()
    {
        GameObject netConfGame = GameObject.Find("NetworkConfigsLoader");
        if (netConfGame != null)
        {
            netManager = netConfGame.GetComponent<NetworkManager>();
        }
        
        gestureDetector = FindObjectOfType<GestureDetectorXR>();
        if (gestureDetector == null)
        {
            GameObject detector = GameObject.Find("GestureDetector");
            if (detector != null)
            {
                gestureDetector = detector.GetComponent<GestureDetectorXR>();
            }
        }
        
        StartCoroutine(PingRoutine());
    }
    
    private IEnumerator PingRoutine()
    {
        is_running = true;
        
        while (is_running)
        {
            yield return new WaitForSeconds(ping_interval);
            
            if (gestureDetector != null && gestureDetector.AreAllConnectionsEstablished())
            {
                SendKeepAlive();
            }
        }
    }
    
    private void SendKeepAlive()
    {
        try
        {
            Debug.Log("Sending keep-alive ping");
            
            if (gestureDetector != null)
            {
                gestureDetector.SendKeepAlivePing();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Keep-alive error: " + e.Message);
        }
    }
    
    public void SendPingToServer()
    {
        if (gestureDetector != null)
        {
        }
    }
    
    void OnDestroy()
    {
        is_running = false;
    }
} 