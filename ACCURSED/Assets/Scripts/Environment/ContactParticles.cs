using System.Collections.Generic;
using SaintsField;
using SaintsField.Playa;
using UnityEngine;

public class ContactParticles : MonoBehaviour
{
    [LayoutStart("Particles Depending On Postion", ELayout.FoldoutBox)]
    [Tooltip("Hitboxes that cause a smaller concetrated burst")][SerializeField] LayerMask preciseLocationHitBox;
    [Tooltip("Place all particles to play on entering contact with an entity")][SerializeField] List<ParticleSystem> specPlayOnEnter;
    [Tooltip("Place all particles to play on exiting contact with an entity")][SerializeField] List<ParticleSystem> specPlayOnExit;


    [LayoutStart("General Particle Burst", ELayout.FoldoutBox)]
    [Tooltip("Hitboxes that cause a general particle burst")][SerializeField] LayerMask generalHitBox;
    [Tooltip("Place all particles to play on entering contact with an entity")][SerializeField] List<ParticleSystem> genPlayOnEnter;
    [Tooltip("Place all particles to play on exiting contact with an entity")][SerializeField] List<ParticleSystem> genPlayOnExit;

    void PlayPrecise(ParticleSystem ps, Vector2 pos)
    {
        // Move the system to the contact point and leave it there: the particle system emits
        // during its own update later in the frame, so restoring the position right after Play()
        // meant the burst always spawned at the original spot.
        // Set the system's Simulation Space to World so live particles don't follow the next move.
        ps.transform.position = new Vector3(pos.x, pos.y, ps.transform.position.z); // keep z for sorting
        ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); // let Play() restart bursts if still running
        ps.Play();
    }

    // Point on this object's collider nearest the thing that touched it
    Vector2 ContactPoint(Collider2D other)
    {
        Collider2D self = GetComponent<Collider2D>();
        Vector2 otherCenter = other.bounds.center;
        return self != null ? self.ClosestPoint(otherCenter) : other.ClosestPoint(transform.position);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if ((preciseLocationHitBox.value & (1 << other.gameObject.layer)) != 0) // check if other is on precise layer
        {
            foreach (ParticleSystem x in specPlayOnEnter)
            {
                PlayPrecise(x, ContactPoint(other));
            }
        }
        else if ((generalHitBox.value & (1 << other.gameObject.layer)) != 0) // check if other is on general layer
        {
            foreach (ParticleSystem x in genPlayOnEnter)
            {
                x.Play();
            }
        }
    }
    void OnTriggerExit2D(Collider2D other)
    {
        if ((preciseLocationHitBox.value & (1 << other.gameObject.layer)) != 0) // check if other is on precise layer
        {
            foreach (ParticleSystem x in specPlayOnExit)
            {
                PlayPrecise(x, ContactPoint(other));
            }
        }
        else if ((generalHitBox.value & (1 << other.gameObject.layer)) != 0) // check if other is on general layer
        {
            foreach (ParticleSystem x in genPlayOnExit)
            {
                x.Play();
            }
        }
    }
}
