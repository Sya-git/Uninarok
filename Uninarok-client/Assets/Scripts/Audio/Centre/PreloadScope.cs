namespace Uninarok.Audio
{
    // SPEC-0013 FR-4, plan 4.5. Map requests end with the map scope; Session requests live until the centre is disposed.
    public enum PreloadScope : byte { Map, Session }
}
