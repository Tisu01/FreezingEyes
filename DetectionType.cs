namespace TooltipFreezeOverlay
{
    public enum DetectionType
    {
        BoundingBox, // Stary detektor + prostokąt
        ExactShape,  // Stary detektor + dokładny crop
        OpenCV       // Nowy detektor OpenCV
    }
}