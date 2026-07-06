# check_model.py
"""
Check if the model is loaded correctly
"""

import os
import joblib
import numpy as np


def check_model():
    """Check if the model exists and works"""
    model_name = 'random_forest'
    model_dir = 'models'
    
    model_path = os.path.join(model_dir, f'{model_name}_model.pkl')
    encoder_path = os.path.join(model_dir, f'{model_name}_encoder.pkl')
    
    if os.path.exists(model_path) and os.path.exists(encoder_path):
        print(f"✅ Model found: {model_path}")
        print(f"✅ Encoder found: {encoder_path}")
        
        model = joblib.load(model_path)
        encoder = joblib.load(encoder_path)
        
        print(f"\n📊 Model Info:")
        print(f"  - Model type: {type(model).__name__}")
        print(f"  - Classes: {list(encoder.classes_)}")
        print(f"  - Number of classes: {len(encoder.classes_)}")
        
        # Test with random landmarks
        test_landmarks = np.random.randn(63)
        test_landmarks = test_landmarks.reshape(1, -1)
        
        pred_proba = model.predict_proba(test_landmarks)[0]
        pred_idx = np.argmax(pred_proba)
        label = encoder.inverse_transform([pred_idx])[0]
        confidence = pred_proba[pred_idx]
        
        print(f"\n🔬 Test Prediction:")
        print(f"  - Label: {label}")
        print(f"  - Confidence: {confidence*100:.2f}%")
        
        return True
    else:
        print(f"❌ Model not found at {model_path}")
        print("   Please run train.py first to create models.")
        return False


if __name__ == "__main__":
    check_model()