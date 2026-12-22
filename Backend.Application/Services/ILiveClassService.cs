using UCR.EB.BioMicroscopeAdmin.Backend.Application.LiveClasses;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

/// <summary>Live classes in progress: who is in each one and what the teacher is showing.</summary>
public interface ILiveClassService
{
    /// <summary>Starts a class on a slide, or returns null if there are already too many.</summary>
    StartedClass? Start(int slideId);

    /// <summary>Returns the class with the given code, or null if there is none.</summary>
    ClassState? Find(string code);

    /// <summary>Adds a student. Returns null if there is no such class.</summary>
    ClassState? Join(string code, string connectionId);

    /// <summary>Adds the teacher. Returns null if there is no such class or the key is wrong.</summary>
    ClassState? Host(string code, string hostKey, string connectionId);

    /// <summary>Changes what the class sees. Returns null if the connection is not the teacher's.</summary>
    ClassState? Show(string code, string connectionId, ClassView view);

    /// <summary>Ends the class. Returns null if the connection is not the teacher's.</summary>
    ClassState? End(string code, string connectionId);

    /// <summary>Removes a connection, of a student or the teacher. Returns null if the class is over.</summary>
    ClassState? Leave(string code, string connectionId);
}
