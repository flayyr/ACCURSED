using System;
using System.Collections.Generic;
using UnityEngine;

public class ActionInstance
{
    public delegate void FunctionCall();

    public ActionSO actionSO;
    public float queueTime { set; get; }
    public bool skipWind { set; get; } = false;
    public int priority { set; get; }


    public bool loaded { set; get; } = false;
    public float finishTime { set; get; } = -1;//time when completed
    public float startTime { set; get; } = -1;//time when wind ended
    public float loadTime { set; get; } = -1;//time when loaded into actionManager
    public bool interrupted { set; get; } = false;
    public FunctionCall onFinish;
    public FunctionCall onStart;

    public ActionInstance(ActionSO actionSO, float currTime, FunctionCall onFinishFunc=null, FunctionCall onStartFunc = null, int priority=0)
    {
        this.actionSO = actionSO;
        queueTime = currTime;
        skipWind = false;
        onFinish = onFinishFunc;
        onStart = onStartFunc;
        this.priority = priority;
    }

    public void UpdateQueueTime() {
        queueTime = Time.time;
    }
}

public class ActionQueuer : MonoBehaviour
{

    public Action OnActionQueued;

    [SerializeField] float queueWindow = 0f;

    PriorityQueue<ActionInstance> actionQueue;

    ActionInstance lastQueuedInstance;
    ActionInstance lastPlayedInstance;

    private void Awake()
    {
        actionQueue = new PriorityQueue<ActionInstance>();
    }

    public ActionInstance QueueAction(ActionSO action, ActionInstance.FunctionCall onFinishFunc = null, ActionInstance.FunctionCall onStartFunc = null, int priority = 0, bool updateIfLatest = false)
    {
        if (updateIfLatest && action == (lastQueuedInstance!=null)?lastQueuedInstance.actionSO:null) {
            lastQueuedInstance.queueTime = Time.time;
            lastQueuedInstance.onFinish = onFinishFunc;
            lastQueuedInstance.onStart = onStartFunc;

            OnActionQueued?.Invoke();
            return lastQueuedInstance;
        }

        ActionInstance instance = new ActionInstance(action, Time.time, onFinishFunc, onStartFunc, priority);
        actionQueue.Enqueue(instance);
        lastQueuedInstance = instance;

        //broadcasts event for character manager, which will process the next attack
        OnActionQueued?.Invoke();

        return instance;
    }

    public ActionInstance GetNextAction()
    {
        //clear actions that were queued too early
        while(actionQueue.Count > 0 && actionQueue.Peek().queueTime + queueWindow < Time.time)
        {
            actionQueue.Dequeue().interrupted = true;
        }

        //if no actions in queue
        if (actionQueue.Count == 0)
        {
            if(lastQueuedInstance != null && !lastQueuedInstance.loaded)//if latest wasnt played, meaning it was dequeued
                lastQueuedInstance = null;
            return null;
        }

        lastPlayedInstance = actionQueue.Dequeue();

        if(lastPlayedInstance == lastQueuedInstance) {
            lastQueuedInstance = null;
        }

        return lastPlayedInstance;
    }

    public void ClearActions()
    {
        while (actionQueue.Count != 0) {
            actionQueue.Dequeue().interrupted = true;
        }

        if(lastPlayedInstance!=null)
            lastPlayedInstance.interrupted = true;

        lastQueuedInstance = null;
        lastPlayedInstance = null;
    }

    public ActionInstance GetLastQueuedInstance() {
        if (lastQueuedInstance == null)
            return null;

        //if (lastQueuedInstance.finishTime != -1) {//latest instance had finished playing;
        //    if (lastQueuedInstance.finishTime + queueWindow < Time.time) {//it finished too long ago to be chained
        //        lastQueuedInstance = null;
        //        return null;
        //    }
        //}

        return lastQueuedInstance; 
    }

    public ActionInstance GetLastPlayedInstance() {
        if (lastPlayedInstance == null)
            return null;

        if (lastPlayedInstance.finishTime != -1) {//latest instance had finished playing;
            if (lastPlayedInstance.finishTime + queueWindow < Time.time) {//it finished too long ago to be chained
                lastPlayedInstance = null;
                return null;
            }
        }

        return lastPlayedInstance;
    }
}
