# collect.py
"""
Data Collection Script - Uses SAME landmark extraction as speech_controller.py
"""

import os
import cv2
import numpy as np
import mediapipe as mp
import pickle
from datetime import datetime


class DataCollector:
    def __init__(self, data_dir="data/collected"):
        self.data_dir = data_dir
        os.makedirs(data_dir, exist_ok=True)
        
        # ─── SAME MEDIAPIPE SETUP AS SPEECH_CONTROLLER ───
        self.mp_hands = mp.solutions.hands
        self.hands = self.mp_hands.Hands(
            static_image_mode=False,
            max_num_hands=1,
            min_detection_confidence=0.7,
            min_tracking_confidence=0.7,
            model_complexity=1
        )
        self.mp_drawing = mp.solutions.drawing_utils
        self.mp_drawing_styles = mp.solutions.drawing_styles
    
    def extract_landmarks(self, frame):
        """
        EXACT SAME landmark extraction as speech_controller.py
        Returns 63 features (21 landmarks × 3 coordinates)
        """
        frame_rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        results = self.hands.process(frame_rgb)
        
        if not results.multi_hand_landmarks:
            return None, None
        
        landmarks = results.multi_hand_landmarks[0]
        landmark_points = []
        
        for lm in landmarks.landmark:
            landmark_points.extend([lm.x, lm.y, lm.z])
        
        return np.array(landmark_points, dtype=np.float32), landmarks
    
    def collect_gesture(self, label, num_samples=200, camera_id=0):
        """Collect gesture samples"""
        cap = cv2.VideoCapture(camera_id)
        
        if not cap.isOpened():
            print("Error: Could not open camera")
            return False
        
        print(f"\n📸 Collecting samples for: '{label}'")
        print(f"   Target: {num_samples} samples")
        print(f"   Features per sample: 63 (21 landmarks × 3 coordinates)")
        print("   Press SPACE to start collecting")
        print("   Press 'q' to quit")
        print("   Hold your hand steady and clear")
        
        samples_collected = 0
        collecting = False
        
        label_dir = os.path.join(self.data_dir, label)
        os.makedirs(label_dir, exist_ok=True)
        
        while True:
            ret, frame = cap.read()
            if not ret:
                break
            
            frame = cv2.flip(frame, 1)
            display_frame = frame.copy()
            
            # ─── EXTRACT LANDMARKS (SAME AS SPEECH_CONTROLLER) ───
            landmarks, landmark_obj = self.extract_landmarks(frame)
            
            if landmarks is not None:
                # Draw landmarks for visual feedback
                self.mp_drawing.draw_landmarks(
                    display_frame, 
                    landmark_obj, 
                    self.mp_hands.HAND_CONNECTIONS,
                    self.mp_drawing_styles.get_default_hand_landmarks_style(),
                    self.mp_drawing_styles.get_default_hand_connections_style()
                )
                
                if collecting and samples_collected < num_samples:
                    # ─── SAVE LANDMARKS (63 FEATURES) ───
                    filename = f"{label}_{samples_collected:04d}.pkl"
                    filepath = os.path.join(label_dir, filename)
                    
                    data = {
                        'landmarks': landmarks,  # 63 features (21 × 3)
                        'label': label,
                        'timestamp': datetime.now().isoformat(),
                        'num_features': 63
                    }
                    
                    with open(filepath, 'wb') as f:
                        pickle.dump(data, f)
                    
                    samples_collected += 1
                    
                    # Show progress
                    progress = int((samples_collected / num_samples) * 100)
                    cv2.rectangle(display_frame, (10, 70), (10 + progress * 2, 90), 
                                (0, 255, 0), -1)
                    
                    cv2.putText(display_frame, f"{samples_collected}/{num_samples}", 
                               (10, 110),
                               cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 1)
            else:
                cv2.putText(display_frame, "No hand detected", (10, 90),
                           cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0, 0, 255), 2)
            
            # Status
            status_text = f"Samples: {samples_collected}/{num_samples}"
            if collecting:
                status_text += " - COLLECTING..."
            else:
                status_text += " - Press SPACE to start"
            
            cv2.putText(display_frame, status_text, (10, 30),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 255, 0), 2)
            cv2.putText(display_frame, f"Label: {label}", (10, 60),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.7, (255, 255, 0), 2)
            
            cv2.imshow('Collect Gesture Data', display_frame)
            
            key = cv2.waitKey(1) & 0xFF
            
            if key == ord(' '):
                if not collecting:
                    collecting = True
                    samples_collected = 0
                    print(f"Started collecting for '{label}'")
            
            elif key == ord('q'):
                break
            
            if samples_collected >= num_samples:
                print(f"✅ Completed collection for '{label}'")
                break
        
        cap.release()
        cv2.destroyAllWindows()
        
        return samples_collected == num_samples
    
    def collect_multiple_gestures(self, gesture_list, samples_per_gesture=200):
        """Collect multiple gestures"""
        for gesture in gesture_list:
            self.collect_gesture(gesture, samples_per_gesture)
            
            print(f"\nGesture '{gesture}' collected!")
            print("Press ENTER to continue to next gesture...")
            input()


def main():
    collector = DataCollector()
    
    print("=" * 60)
    print("🤟 SIGN LANGUAGE DATA COLLECTOR")
    print("=" * 60)
    print("📌 Uses SAME landmark extraction as speech_controller.py")
    print("📌 Features: 63 (21 landmarks × 3 coordinates)")
    print("📌 Each sign needs 200-300 samples for good accuracy")
    print("=" * 60)
    
    print("\nWhat would you like to collect?")
    print("1. Alphabet (A-Z)")
    print("2. Words (hello, thank_you, please, yes, no, help, good, love)")
    print("3. Custom")
    
    choice = input("Enter choice (1, 2, or 3): ").strip()
    
    samples = int(input("Enter samples per gesture (recommended 200-300): ") or "200")
    
    if choice == "1":
        gestures = [chr(i) for i in range(ord('A'), ord('Z') + 1)]
        collector.collect_multiple_gestures(gestures, samples_per_gesture=samples)
    elif choice == "2":
        gestures = ["hello", "thank_you", "please", "yes", "no", "help", "good", "love"]
        collector.collect_multiple_gestures(gestures, samples_per_gesture=samples)
    elif choice == "3":
        gestures = input("Enter gesture names separated by commas: ").split(",")
        gestures = [g.strip() for g in gestures]
        collector.collect_multiple_gestures(gestures, samples_per_gesture=samples)
    else:
        print("Invalid choice")
    
    print("\n🎉 Data collection complete!")
    print("📊 Features saved: 63 per sample")
    print("🚀 Now run train.py to train the model")


if __name__ == "__main__":
    main()