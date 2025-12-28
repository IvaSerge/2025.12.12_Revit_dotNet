
I have a list of systems. Each system represents an XYZ[] array. If XYZ[].Count = 1 - this is a point.
If 2 - this is a line with a starting and ending point. Unfortunately, we do not know which point in
the list is the start and which is the end of the line.

The general structure of the systems list:
SystemsList =
(Starting point),
(list of points and lines) - inside there can be any number of non-zero points or lines (list of points and lines) (list of points and lines) (list of points and lines) (list of points and lines)] ... The quantity can be any or none at all
(point without system)
(point without system)
(point without system) The last points: one or more.

The task is to plot a route through this list and obtain a unique list of non-repeating points.
For a more universal check of conditions, I suggest first creating a list of lines according to certain rules.
Then parse the lines into start and end points.

1. checkPoint = startPoint.

2. Create an empty list globalLinesList (maybe a queue?) - where we will add newly created and verified lines.

3.1. For each system in the systems list:
	If this is only the starting point, we cannot obtain any lines. Move to the next list.

3.2 If these are subsequent elements:
3.2.1 Create a line connecting the checkPoint and the first element in the list by running the method CreateConnectionLineByFirstPointAndArray.
3.2.2 Add the line to the globalLinesList.
3.2.3 The next checkPoint - the last point of the last element in globalLinesList.
3.2.4 For each other element in the net:
	- If it is a line
		- sort the line by start point.
	- If it is a point
		- CreateLineByPoints(checkPoint, currentPoint). 
		- Add new sorted lines to globalLinesList.
		
4. Convert globalLinesList to a points list, create globalPointsList XYZ (maybe a queue).
4.1 If globalPointsList is empty - add line (startPoint, endPoint) to the list.
4.2 If checkPoint = globalPointsList[-1]
	- For each currentPoint in the line:
		- If (startPoint == checkPoint) continue.
		- Else checkPoint = currentPoint, add currentPoint to globalPointsXYZ.


CreateConnectionLineByFirstPointAndGroup(startPoint, list of points):
	- Check what is in the list of points.
	- If the number of elements in the list = 1 - this is a point. 
		- Need to run the method to build lines between two points: CreateLineByPoints. 
		- return runs from previous step
	- If the number of points in the list = 2: 
		- Need to run the method to sort points inside by the principle of closest to the starting point.
		- SortLinePointsByStartPoint(startPoint, [firstPoint, secondPoint]).
		- Then run the method to build ordered lines by the line.
		- For the first obtained ordered line, run the method to get connecting straight lines:
			- GetConnectionLines(startPoint, lineStartPoint, lineEndPoint). Return the list of ordered lines.

CreateConnectionLineByFirstPointAndGroup(startPoint, list of points):
	- Check what is in the list of points.
	- If the number of elements in the list = 1 - this is a point. 
		- Need to run the method to build lines between two points: CreateLineByPoints. 
		- return runs from previous step
	- If the number of points in the list = 2: 
		- find altitude point from startPoint to the first line.
		- Need to run the method to sort points inside by the principle of closest to the starting point.
		- SortLinePointsByStartPoint(startPoint, [firstPoint, secondPoint]).
		- for first sorted line replace firstPoint by footPoint. new line need to be [footPoint, secondPoint] <=== new action, that will create Altitued
		- create new list for sorting based on listOfPoints by principle. Replace first line in index[0] by newLine <== new action
		- Then run the method to build ordered lines by the line.
		- For the first obtained ordered line, run the method to get connecting straight lines:
			- GetConnectionLines(startPoint, lineStartPoint, lineEndPoint). Return the list of ordered lines.

SortLineByStartPoint(startPoint, [firstPoint, secondPoint]):
	- If firstPoint.DistanceTo(startPoint) < secondPoint.DistanceTo(startPoint)
		-Return [firstPoint, secondPoint].
	- Else: Return [secondPoint, firstPoint].


/// In Revit points XYZ may be slightly different the best approach is to check distance to the points like: 
///	Point1.X = 0.000001 and Point2.X = 0.000002. The difference is miserable but result will be Point1 != Point2
/// Wherever is needed Point1 == Point2 this menthod to be implemented
CheckPointsEquality (Point1, Point2)
if Point1.DistanceTo(Point2) < 0.01 return True
else return False




CreateConnectionLineByFirstPointAndGroup(startPoint, list of points):
	- Check what is in the list of points.
	- If the number of elements in the list = 1 - this is a point. 
		- Need to run the method to build lines between two points: CreateLineByPoints. 
		- return runs from previous step
	- If the number of points in the list = 2: 
		- find altitude point from startPoint to the first line.
		- Need to run the method to sort points inside by the principle of closest to the starting point.
		- SortLinePointsByStartPoint(startPoint, [firstPoint, secondPoint]).
		- for first sorted line replace firstPoint by footPoint. new line need to be [footPoint, secondPoint] <=== new action, that will create Altitued
		- create new list for sorting based on listOfPoints by principle. Replace first line in index[0] by newLine <== new action
		- Then run the method to build ordered lines by the line.
		- For the first obtained ordered line, run the method to get connecting straight lines:
			- GetConnectionLines(startPoint, lineStartPoint, lineEndPoint). Return the list of ordered lines.

