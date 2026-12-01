using System.Collections;
using Unity.PerformanceTesting;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

public class PerformanceTests
{
        [UnityTest, Performance, Version("4")]
        public IEnumerator MainSceneFrameTime_StartPosition()
        {
            SceneManager.LoadScene("Level/Scenes/MainScene", LoadSceneMode.Single);
    
            // Measure initial time of first 25 frames after loading the scene
            using(Measure.Frames().Scope("FrameTime.FirstFramesAfterLoadingScene"))
            {
                for (var i = 0; i < 25; i++)
                {
                    yield return null;
                }
            }
    
            // Measure frame times for ten seconds during rest of the scene
            using (Measure.Frames().Scope("FrameTime.Main"))
            {
                yield return new WaitForSeconds(10);
            }
        }

}
